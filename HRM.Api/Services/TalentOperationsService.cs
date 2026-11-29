using System.Text;
using HRM.Api.Infrastructure;
using HRM.Models;
using HRM.Services.Interfaces;
using HRM.TalentManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace HRM.Services;

public sealed record TalentExportFile(byte[] Content, string FileName, string ContentType = "text/csv; charset=utf-8");

public sealed class TalentOperationsService(IDbContextFactory<HrmTeContext> factory, IUserAccessService access)
{
    public async Task<TalentExportFile> ExportCycleCsvAsync(int cycleId, CancellationToken ct = default)
    {
        var actor = await access.RequireContextAsync(); var org = await access.GetCurrentOrganisationIdAsync();
        var allowed = actor.IsSuperAdministrator || actor.IsOrganisationAdmin || actor.IsHRHead || actor.IsHRManager ||
            await access.HasPermissionAsync(TalentPermissions.Export);
        if (!allowed || org <= 0 || (!actor.IsSuperAdministrator && !await access.HasOrganisationAccessAsync(org)))
            throw new UnauthorizedAccessException("Talent export permission is required.");
        await using var db = await factory.CreateDbContextAsync(ct);
        var cycle = await db.TalentCycles.AsNoTracking().SingleOrDefaultAsync(x => x.AssessmentCycleId == cycleId && x.OrganisationId == org && x.IsValid, ct)
            ?? throw new KeyNotFoundException("Talent cycle was not found.");
        var rows = await db.TalentAssessments.AsNoTracking().Where(x => x.AssessmentCycleId == cycleId && x.OrganisationId == org && x.IsValid)
            .OrderBy(x => x.IndividualId).Select(x => new
            {
                x.AssessmentId, x.IndividualId,
                Employee = db.Individuals.Where(i => i.BusinessEntityId == x.IndividualId).Select(i => i.FirstNameEnglish + " " + i.LastNameEnglish).FirstOrDefault(),
                x.JobId, x.OrganisationStructureId, x.Status, x.PerformanceScorePercent, x.PotentialScorePercent, x.PerformanceBand, x.PotentialBand,
                x.RecommendedBoxNumber, BoxName = db.TalentMatrixCategories.Where(b => b.OrganisationId == org && b.BoxNumber == x.RecommendedBoxNumber && b.IsValid).Select(b => b.Name).FirstOrDefault(),
                x.CompletenessPercent, x.EvidenceCoveragePercent, x.FinalisedAtUtc
            }).ToListAsync(ct);
        var csv = new StringBuilder();
        csv.AppendLine("AssessmentId,IndividualId,Employee,JobId,OrganisationStructureId,Status,PerformanceScore,PotentialScore,PerformanceBand,PotentialBand,BoxNumber,BoxName,CompletenessPercent,EvidenceCoveragePercent,FinalisedAtUtc");
        foreach (var x in rows) csv.AppendLine(string.Join(',', Csv(x.AssessmentId), Csv(x.IndividualId), Csv(x.Employee), Csv(x.JobId), Csv(x.OrganisationStructureId), Csv(x.Status),
            Csv(x.PerformanceScorePercent), Csv(x.PotentialScorePercent), Csv(x.PerformanceBand), Csv(x.PotentialBand), Csv(x.RecommendedBoxNumber), Csv(x.BoxName),
            Csv(x.CompletenessPercent), Csv(x.EvidenceCoveragePercent), Csv(x.FinalisedAtUtc?.ToString("O"))));
        return new(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), $"Talent_{Safe(cycle.Name)}_{DateTime.UtcNow:yyyyMMdd}.csv");
    }
    private static string Csv(object? value) => $"\"{Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)?.Replace("\"", "\"\"")}\"";
    private static string Safe(string value) => string.Concat(value.Select(x => char.IsLetterOrDigit(x) ? x : '_')).Trim('_');
}

public sealed class TalentReminderProcessor(IDbContextFactory<HrmTeContext> factory)
{
    public async Task<int> RunAsync(DateTime utcNow, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct); var today = utcNow.Date; var horizon = today.AddDays(7);
        var cycles = await db.TalentCycles.AsNoTracking().Where(x => x.IsValid && x.Status != TalentCycleStatuses.Cancelled && x.Status != TalentCycleStatuses.Archived && x.Status != TalentCycleStatuses.Finalised && x.SubmissionDeadline <= horizon)
            .Select(x => new { x.AssessmentCycleId, x.OrganisationId, x.Name, x.SubmissionDeadline }).ToListAsync(ct);
        var added = 0;
        foreach (var cycle in cycles)
        {
            var pending = await db.TalentEvaluators.AsNoTracking().Where(x => x.OrganisationId == cycle.OrganisationId && x.IsValid && x.Status != "Submitted" &&
                db.TalentAssessments.Any(a => a.AssessmentId == x.AssessmentId && a.AssessmentCycleId == cycle.AssessmentCycleId && a.IsValid))
                .Select(x => new { x.AssessmentId, x.EvaluatorIndividualId }).Distinct().ToListAsync(ct);
            var people = pending.Select(x => x.EvaluatorIndividualId).Distinct().ToList();
            var users = await db.Users.AsNoTracking().Where(x => people.Contains(x.BusinessEntityID) && x.IsActive && x.UserOrganisation != null && x.UserOrganisation.BusinessEntityID == cycle.OrganisationId)
                .Select(x => new { x.UserId, IndividualId = x.BusinessEntityID }).ToListAsync(ct);
            foreach (var item in pending)
            foreach (var user in users.Where(x => x.IndividualId == item.EvaluatorIndividualId))
            {
                var overdue = cycle.SubmissionDeadline.Date < today; var message = overdue
                    ? $"Talent assessment for {cycle.Name} is overdue. Submit your assigned ratings."
                    : $"Talent assessment for {cycle.Name} is due {cycle.SubmissionDeadline:dd MMM yyyy}.";
                var url = $"/online/talent/assessments/{item.AssessmentId}";
                if (await db.StaffNotifications.AnyAsync(x => x.UserId == user.UserId && x.Kind == "Talent" && x.Message == message && x.Url == url && x.CreatedAtUtc >= today, ct)) continue;
                db.StaffNotifications.Add(new() { UserId = user.UserId, IndividualId = user.IndividualId, OrganisationId = cycle.OrganisationId, Kind = "Talent", Message = message, Url = url, CreatedAtUtc = utcNow }); added++;
            }
        }
        var reviews = await db.TalentDevelopmentPlans.AsNoTracking().Where(x => x.IsValid && x.Status == "Active" && x.NextReviewDate.HasValue && x.NextReviewDate <= horizon)
            .Select(x => new { x.DevelopmentPlanId, x.OrganisationId, x.IndividualId, x.NextReviewDate }).ToListAsync(ct);
        foreach (var plan in reviews)
        {
            var users = await db.Users.AsNoTracking().Where(x => x.BusinessEntityID == plan.IndividualId && x.IsActive && x.UserOrganisation != null && x.UserOrganisation.BusinessEntityID == plan.OrganisationId).Select(x => x.UserId).ToListAsync(ct);
            var message = $"Your Talent development plan review is due {plan.NextReviewDate:dd MMM yyyy}.";
            foreach (var user in users)
            {
                if (await db.StaffNotifications.AnyAsync(x => x.UserId == user && x.Kind == "Talent" && x.Message == message && x.CreatedAtUtc >= today, ct)) continue;
                db.StaffNotifications.Add(new() { UserId = user, IndividualId = plan.IndividualId, OrganisationId = plan.OrganisationId, Kind = "Talent", Message = message, Url = "/online/talent", CreatedAtUtc = utcNow }); added++;
            }
        }
        if (added > 0) await db.SaveChangesAsync(ct); return added;
    }
}

public sealed class TalentReminderWorker(IServiceScopeFactory scopes, ILogger<TalentReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        do
        {
            try
            {
                using var scope = scopes.CreateScope(); var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<HrmTeContext>>(); await using var db = await factory.CreateDbContextAsync(stoppingToken);
                await using var lease = await SqlAppLock.TryAcquireAsync(db, "HRM_TalentReminderWorker", stoppingToken); if (lease is null) continue;
                var count = await scope.ServiceProvider.GetRequiredService<TalentReminderProcessor>().RunAsync(DateTime.UtcNow, stoppingToken);
                if (count > 0) logger.LogInformation("Created {Count} Talent reminders.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Talent reminder processing failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
