using System.Text.Json;
using HRM.ActivityLogs.Abstractions;
using HRM.ActivityLogs.Models;
using HRM.AuditLogs.Abstractions;
using HRM.AuditLogs.Models;
using HRM.Helpers;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Scoring;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Talent;

/// <summary>Resolved, server-validated caller. OrganisationId is always taken from the session, never from client input.</summary>
public sealed class TalentActor
{
    private readonly IUserAccessService _access;
    private readonly Dictionary<string, bool> _cache = new(StringComparer.OrdinalIgnoreCase);
    public TalentActor(IUserAccessService access, int userId, int individualId, int organisationId, string name, bool isSuper)
    { _access = access; UserId = userId; IndividualId = individualId; OrganisationId = organisationId; Name = name; IsSuperAdministrator = isSuper; }
    public int UserId { get; }
    public int IndividualId { get; }
    public int OrganisationId { get; }
    public string Name { get; }
    public bool IsSuperAdministrator { get; }

    /// <summary>Explicit permission only. Super administrators do NOT gain implicit access to confidential talent data.</summary>
    public async Task<bool> HasAsync(string permission)
    {
        if (_cache.TryGetValue(permission, out var v)) return v;
        return _cache[permission] = await _access.HasPermissionAsync(permission);
    }
}

public abstract class TalentServiceBase(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity)
{
    protected IDbContextFactory<HrmTeContext> Factory { get; } = factory;
    protected IUserAccessService Access { get; } = access;
    protected IAuditLogService Audit { get; } = audit;
    protected IActivityLogService Activity { get; } = activity;

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected async Task<TalentActor> ActorAsync()
    {
        var ctx = await Access.RequireContextAsync();
        var org = await Access.GetCurrentOrganisationIdAsync();
        if (org <= 0 || !(ctx.IsSuperAdministrator || await Access.HasOrganisationAccessAsync(org)))
            throw new UnauthorizedAccessException("Talent data is restricted to your current organisation.");
        return new TalentActor(Access, ctx.UserId, ctx.IndividualId, org, ctx.FullName, ctx.IsSuperAdministrator);
    }

    protected static async Task RequireAsync(TalentActor actor, params string[] anyOf)
    {
        foreach (var p in anyOf) if (await actor.HasAsync(p)) return;
        throw new UnauthorizedAccessException("You do not have permission for this talent operation.");
    }

    /// <summary>Individuals the actor may see beyond their own record, per scope permissions.</summary>
    protected async Task<(bool Organisation, HashSet<int>? Scoped)> VisibleEmployeesAsync(HrmTeContext db, TalentActor actor, IEnumerable<int> candidates, CancellationToken ct)
    {
        if (await actor.HasAsync(TalentPermissions.ViewOrganisation)) return (true, null);
        if (await actor.HasAsync(TalentPermissions.ViewDepartment) || await actor.HasAsync(TalentPermissions.ViewTeam) || await actor.HasAsync(TalentPermissions.View))
        {
            var resolved = await OrganisationalAccessScopeResolver.ResolveCurrentUserAsync(db, Access, actor.OrganisationId, ct: ct);
            return (false, await OrganisationalAccessScopeResolver.FilterAuthorisedEmployeesAsync(db, resolved, candidates, ct: ct));
        }
        return (false, []);
    }

    protected async Task<bool> CanViewEmployeeAsync(HrmTeContext db, TalentActor actor, int individualId, CancellationToken ct)
    {
        var (all, scoped) = await VisibleEmployeesAsync(db, actor, [individualId], ct);
        return all || (scoped?.Contains(individualId) ?? false);
    }

    /// <summary>Restricts an assessment query to employees inside the caller's authorised scope (aggregate views: no evaluator or own-record shortcuts).</summary>
    protected async Task<IQueryable<TalentAssessment>> ScopedAsync(HrmTeContext db, TalentActor actor, IQueryable<TalentAssessment> q, CancellationToken ct)
    {
        var candidates = await q.Select(a => a.IndividualId).Distinct().ToListAsync(ct);
        var (all, scoped) = await VisibleEmployeesAsync(db, actor, candidates, ct);
        if (all) return q;
        var scope = scoped ?? [];
        return q.Where(a => scope.Contains(a.IndividualId));
    }

    protected async Task AuditAsync(TalentActor actor, string action, string entityType, object id, string description, string? reason = null, params AuditPropertyChange[] changes)
    {
        await Audit.RecordAsync(new AuditLogRequest
        {
            OrganisationId = actor.OrganisationId, UserId = actor.UserId, UserName = actor.Name, Module = "Talent",
            Action = action, EntityType = entityType, EntityId = id.ToString() ?? "", Description = description, Reason = reason, Changes = [.. changes]
        });
        // Operational activity: identifiers only, never scores or feedback text.
        await Activity.EnqueueAsync(new ActivityLogRequest
        {
            OrganisationId = actor.OrganisationId, UserId = actor.UserId, UserName = actor.Name, Category = ActivityCategory.Administration,
            ActivityType = "Talent." + action, Module = "Talent", Action = action, Description = description,
            TargetEntityType = entityType, TargetEntityId = id.ToString()
        });
    }

    /// <summary>Individual in-app notification only. Never carries scores or classifications; never uses shared channels.</summary>
    protected static async Task NotifyAsync(HrmTeContext db, int organisationId, int individualId, string message, string url)
    {
        var userId = await db.Users.AsNoTracking().Where(u => u.BusinessEntityID == individualId).Select(u => (int?)u.UserId).FirstOrDefaultAsync();
        if (userId is null) return;
        db.StaffNotifications.Add(new StaffNotification { UserId = userId.Value, IndividualId = individualId, OrganisationId = organisationId, Kind = "Talent", Message = message, Url = url, CreatedAtUtc = DateTime.UtcNow });
    }

    protected static async Task<Dictionary<int, string>> NamesAsync(HrmTeContext db, IEnumerable<int> ids, CancellationToken ct)
    {
        var set = ids.Where(i => i > 0).Distinct().ToArray();
        var rows = await db.Individuals.AsNoTracking().Where(i => set.Contains(i.BusinessEntityId))
            .Select(i => new { i.BusinessEntityId, i.FirstNameEnglish, i.LastNameEnglish }).ToListAsync(ct);
        return rows.ToDictionary(r => r.BusinessEntityId, r => $"{r.FirstNameEnglish} {r.LastNameEnglish}".Trim());
    }

    /// <summary>Builds the scoring configuration for a framework version from persisted criteria, weights and source weights.</summary>
    protected static async Task<(ScoringConfiguration Config, TalentAssessmentFrameworkVersion Version)> LoadConfigAsync(HrmTeContext db, int versionId, CancellationToken ct)
    {
        var v = await db.TalentFrameworkVersions.AsNoTracking().SingleAsync(x => x.AssessmentFrameworkVersionId == versionId, ct);
        var criteria = await db.TalentCriteria.AsNoTracking().Where(c => c.AssessmentFrameworkVersionId == versionId && c.IsValid).ToListAsync(ct);
        var weights = await db.TalentCriterionWeights.AsNoTracking().Where(w => w.AssessmentFrameworkVersionId == versionId && w.IsValid).ToListAsync(ct);
        var sources = await db.TalentSourceWeights.AsNoTracking().Where(s => s.AssessmentFrameworkVersionId == versionId && s.IsValid).ToListAsync(ct);
        var list = criteria.Select(c => new ScoringCriterion(c.AssessmentCriterionId, c.Code, c.Dimension,
            weights.FirstOrDefault(w => w.AssessmentCriterionId == c.AssessmentCriterionId && w.IsActive)?.WeightPercent ?? 0m, c.IsMandatory, c.IsActive &&
            weights.Any(w => w.AssessmentCriterionId == c.AssessmentCriterionId && w.IsActive))).ToList();
        var src = sources.Select(s => new ScoringSourceWeight(s.SourceType, s.PerformanceWeightPercent, s.PotentialWeightPercent, s.IncludeInNumericalScore, s.MinimumRespondentCount)).ToList();
        return (new ScoringConfiguration(list, src, v.LowUpperThreshold, v.HighLowerThreshold, v.MaxRatingValue, v.MinimumEvaluatorSources, v.AllowNotApplicableReweighting, v.AllowMissingSourceReweighting), v);
    }

    protected static string BoxName(int? box) => box is null ? "" : TalentDefaults.MatrixBoxes.FirstOrDefault(b => b.BoxNumber == box)?.Name ?? "";
}
