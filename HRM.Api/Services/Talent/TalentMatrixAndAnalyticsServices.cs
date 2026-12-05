using HRM.ActivityLogs.Abstractions;
using HRM.AuditLogs.Abstractions;
using HRM.AuditLogs.Models;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Application.Abstractions;
using HRM.TalentManagement.Application.Contracts;
using HRM.TalentManagement.Domain.Constants;
using HRM.TalentManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services.Talent;

public sealed class TalentMatrixService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity)
    : TalentServiceBase(factory, access, audit, activity), ITalentMatrixService
{
    public async Task<TalentMatrixDto> GetMatrixAsync(TalentAssessmentFilter f, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ViewOrganisation, TalentPermissions.ViewDepartment, TalentPermissions.ViewTeam, TalentPermissions.View);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var cycleId = f.CycleId ?? await db.TalentCycles.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid && c.Status != TalentCycleStatuses.Draft && c.Status != TalentCycleStatuses.Cancelled)
            .OrderByDescending(c => c.PeriodEnd).Select(c => (int?)c.AssessmentCycleId).FirstOrDefaultAsync(ct);
        var categories = await db.TalentMatrixCategories.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid).OrderByDescending(c => c.MatrixConfigurationId).ToListAsync(ct);
        var cfg = await db.TalentMatrixConfigurations.AsNoTracking().Where(m => m.OrganisationId == actor.OrganisationId && m.IsActive).OrderByDescending(m => m.VersionNumber).FirstOrDefaultAsync(ct);
        TalentMatrixCellDto Cell(int box, int count, int assessed)
        {
            var d = TalentDefaults.MatrixBoxes.First(x => x.BoxNumber == box);
            var c = categories.FirstOrDefault(x => x.BoxNumber == box);
            return new(box, c?.Code ?? d.Code, c?.Name ?? d.Name, c?.Description ?? d.Description, c?.ColorHex ?? d.ColorHex, d.PerformanceBand, d.PotentialBand, count, assessed == 0 ? 0m : Math.Round(count * 100m / assessed, 1));
        }
        if (cycleId is null) return new(null, null, 0, 0, 0, [.. Enumerable.Range(1, 9).Select(b => Cell(b, 0, 0))], cfg?.PerformanceLowUpperThreshold ?? 60m, cfg?.PerformanceHighLowerThreshold ?? 80m);

        var all = db.TalentAssessments.AsNoTracking().Where(a => a.OrganisationId == actor.OrganisationId && a.AssessmentCycleId == cycleId && a.IsValid && a.Status != TalentAssessmentStatuses.Cancelled);
        if (f.OrganisationStructureId is int s) all = all.Where(a => a.OrganisationStructureId == s);
        if (f.JobTypeId is int jt) { var jobs = db.Jobs.Where(j => j.OrganisationID == actor.OrganisationId && j.JobTypeId == jt).Select(j => j.JobId); all = all.Where(a => jobs.Contains(a.JobId)); }
        if (!string.IsNullOrWhiteSpace(f.Status)) all = all.Where(a => a.Status == f.Status);
        var scoped = await ScopedAsync(db, actor, all, ct);
        var total = await scoped.CountAsync(ct);
        var placed = scoped.Where(a => a.RecommendedBoxNumber != null && (a.Status == TalentAssessmentStatuses.Submitted || a.Status == TalentAssessmentStatuses.Calibration || a.Status == TalentAssessmentStatuses.PendingApproval ||
            a.Status == TalentAssessmentStatuses.Approved || a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged));
        var counts = await placed.GroupBy(a => a.RecommendedBoxNumber!.Value).Select(g => new { Box = g.Key, N = g.Count() }).ToListAsync(ct);
        var assessed = counts.Sum(c => c.N);
        var name = await db.TalentCycles.AsNoTracking().Where(c => c.AssessmentCycleId == cycleId).Select(c => c.Name).FirstOrDefaultAsync(ct);
        return new(cycleId, name, total, assessed, total - assessed, [.. Enumerable.Range(1, 9).Select(b => Cell(b, counts.FirstOrDefault(c => c.Box == b)?.N ?? 0, assessed))],
            cfg?.PerformanceLowUpperThreshold ?? 60m, cfg?.PerformanceHighLowerThreshold ?? 80m);
    }
}

public sealed class TalentAnalyticsService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access, IAuditLogService audit, IActivityLogService activity)
    : TalentServiceBase(factory, access, audit, activity), ITalentAnalyticsService
{
    public async Task<TalentDashboardDto> GetDashboardAsync(int? cycleId, CancellationToken ct = default)
    {
        var actor = await ActorAsync();
        await RequireAsync(actor, TalentPermissions.ViewAnalytics, TalentPermissions.ViewOrganisation, TalentPermissions.ViewDepartment, TalentPermissions.ViewTeam);
        await using var db = await Factory.CreateDbContextAsync(ct);
        cycleId ??= await db.TalentCycles.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid && c.Status != TalentCycleStatuses.Draft && c.Status != TalentCycleStatuses.Cancelled).OrderByDescending(c => c.PeriodEnd).Select(c => (int?)c.AssessmentCycleId).FirstOrDefaultAsync(ct);
        var baseQ = db.TalentAssessments.AsNoTracking().Where(a => a.OrganisationId == actor.OrganisationId && a.IsValid && a.Status != TalentAssessmentStatuses.Cancelled);
        var scopedAll = await ScopedAsync(db, actor, baseQ, ct);
        var cycleName = cycleId is null ? null : await db.TalentCycles.AsNoTracking().Where(c => c.AssessmentCycleId == cycleId).Select(c => c.Name).FirstOrDefaultAsync(ct);
        if (cycleId is null) return new(null, null, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, [], [], [], []);
        var q = scopedAll.Where(a => a.AssessmentCycleId == cycleId);
        var total = await q.CountAsync(ct);
        string[] evaluatedStatuses = [TalentAssessmentStatuses.Submitted, TalentAssessmentStatuses.Calibration, TalentAssessmentStatuses.PendingApproval, TalentAssessmentStatuses.Approved, TalentAssessmentStatuses.Finalised, TalentAssessmentStatuses.Acknowledged];
        var evaluatedQ = q.Where(a => evaluatedStatuses.Contains(a.Status) && a.RecommendedBoxNumber != null);
        var evaluated = await evaluatedQ.CountAsync(ct);
        var boxes = await evaluatedQ.GroupBy(a => a.RecommendedBoxNumber!.Value).Select(g => new { Box = g.Key, N = g.Count() }).ToListAsync(ct);
        int Box(int b) => boxes.FirstOrDefault(x => x.Box == b)?.N ?? 0;
        async Task<List<TalentDistributionPointDto>> Dist(IQueryable<string?> bands)
        {
            var g = await bands.Where(b => b != null).GroupBy(b => b).Select(x => new { x.Key, N = x.Count() }).ToListAsync(ct);
            return [.. new[] { TalentBands.Low, TalentBands.Medium, TalentBands.High }.Select(b => new TalentDistributionPointDto(b, g.FirstOrDefault(x => x.Key == b)?.N ?? 0))];
        }
        var perf = await Dist(evaluatedQ.Select(a => a.PerformanceBand));
        var pot = await Dist(evaluatedQ.Select(a => a.PotentialBand));
        var dept = await evaluatedQ.Where(a => a.OrganisationStructureId != null && a.PerformanceScorePercent != null && a.PotentialScorePercent != null)
            .GroupBy(a => a.OrganisationStructureId!.Value).Select(g => new { Id = g.Key, N = g.Count(), P = g.Average(x => x.PerformanceScorePercent!.Value), Q = g.Average(x => x.PotentialScorePercent!.Value) }).ToListAsync(ct);
        var deptIds = dept.Select(d => d.Id).ToArray();
        var deptNames = await db.OrganisationStructures.AsNoTracking().Where(s => deptIds.Contains(s.OrganisationStructureId)).ToDictionaryAsync(s => s.OrganisationStructureId, s => s.Name, ct);
        var trendRows = await scopedAll.Where(a => (a.Status == TalentAssessmentStatuses.Finalised || a.Status == TalentAssessmentStatuses.Acknowledged) && a.PerformanceScorePercent != null && a.PotentialScorePercent != null)
            .GroupBy(a => a.AssessmentCycleId).Select(g => new { Cycle = g.Key, N = g.Count(), P = g.Average(x => x.PerformanceScorePercent!.Value), Q = g.Average(x => x.PotentialScorePercent!.Value) }).ToListAsync(ct);
        var cycleIds = trendRows.Select(t => t.Cycle).ToArray();
        var cycles = await db.TalentCycles.AsNoTracking().Where(c => cycleIds.Contains(c.AssessmentCycleId)).ToListAsync(ct);
        var trend = trendRows.Join(cycles, t => t.Cycle, c => c.AssessmentCycleId, (t, c) => new TalentTrendPointDto(c.Name, c.PeriodEnd, Math.Round(t.P, 2), Math.Round(t.Q, 2), t.N)).OrderBy(t => t.PeriodEnd).TakeLast(8).ToList();
        var scopedInds = await q.Select(a => a.IndividualId).Distinct().ToListAsync(ct);
        var plans = await db.TalentDevelopmentPlans.AsNoTracking().CountAsync(p => p.OrganisationId == actor.OrganisationId && p.IsValid && p.Status == "Active" && scopedInds.Contains(p.IndividualId), ct);
        decimal coverage = 0m;
        if (await actor.HasAsync(TalentPermissions.ManageSuccession))
        {
            var crit = await db.TalentCriticalPositions.AsNoTracking().Where(c => c.OrganisationId == actor.OrganisationId && c.IsValid && c.IsActive).Select(c => c.CriticalPositionId).ToListAsync(ct);
            if (crit.Count > 0)
            {
                var covered = await db.TalentSuccessionCandidates.AsNoTracking().Where(c => c.IsValid && (c.ReadinessStatus == TalentReadinessStatuses.ReadyNow || c.ReadinessStatus == TalentReadinessStatuses.ReadyWithinOneYear))
                    .Join(db.TalentSuccessionPlans, c => c.SuccessionPlanId, p => p.SuccessionPlanId, (c, p) => p.CriticalPositionId).Distinct().CountAsync(id => crit.Contains(id), ct);
                coverage = Math.Round(covered * 100m / crit.Count, 1);
            }
        }
        return new(cycleId, cycleName, total, evaluated, total - evaluated, total == 0 ? 0m : Math.Round(evaluated * 100m / total, 1), Box(9), Box(6), Box(8), Box(1), plans, coverage, perf, pot,
            [.. dept.Select(d => new TalentGroupComparisonDto(deptNames.GetValueOrDefault(d.Id) ?? $"#{d.Id}", d.N, Math.Round(d.P, 1), Math.Round(d.Q, 1))).OrderByDescending(d => d.Count)], trend);
    }
}
