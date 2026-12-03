using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Services.Payroll;

public sealed class RemunerationHistoryService : IRemunerationHistoryService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly ILogger<RemunerationHistoryService> _logger;

    public RemunerationHistoryService(
        IDbContextFactory<HrmTeContext> factory,
        ILogger<RemunerationHistoryService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<List<EmployeeRemunerationHistoryDto>> GetEmployeeHistoryAsync(
        int organisationId, int individualId, int? jobId = null, string? componentCode = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.EmployeeRemunerationHistories
            .AsNoTracking()
            .Where(h => h.OrganisationId == organisationId && h.IndividualId == individualId);

        if (jobId.HasValue)
            query = query.Where(h => h.JobId == jobId.Value);

        if (!string.IsNullOrWhiteSpace(componentCode))
            query = query.Where(h => h.ComponentCode == componentCode.Trim());

        var rows = await query
            .OrderByDescending(h => h.EffectiveFrom)
            .ThenBy(h => h.ComponentCode)
            .ToListAsync(ct);

        var emp = await db.Individuals.AsNoTracking()
            .Where(i => i.BusinessEntityId == individualId)
            .Select(i => new { Name = (i.FirstNameEnglish + " " + i.LastNameEnglish).Trim() })
            .FirstOrDefaultAsync(ct);

        var empNo = await db.Staffs.AsNoTracking()
            .Where(s => s.IndividualId == individualId)
            .Select(s => s.EmployeeNumber)
            .FirstOrDefaultAsync(ct) ?? $"EMP-{individualId}";

        string empName = emp?.Name ?? $"Staff #{individualId}";

        return rows.Select(h => new EmployeeRemunerationHistoryDto(
            h.EmployeeRemunerationHistoryId,
            h.OrganisationId,
            h.DivisionStructureId,
            h.IndividualId,
            empName,
            empNo,
            h.JobId,
            h.PositionId,
            h.PositionMatrixId,
            h.JobMatrixId,
            h.StepNumber,
            h.GradeCode,
            h.ComponentCode,
            h.ComponentName,
            h.ComponentType,
            h.Rate,
            h.RateType,
            h.CurrencyTypeId,
            h.IsPensionable,
            h.IsTaxable,
            h.IsProratable,
            h.EffectiveFrom,
            h.EffectiveTo,
            h.IsActive,
            h.SourceType,
            h.SourceReference,
            h.Remarks
        )).ToList();
    }

    public async Task<EmployeeRemunerationHistoryDto> RecordRemunerationAsync(
        int organisationId, RecordRemunerationHistoryInput input, int actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.ComponentCode))
            throw new InvalidOperationException("Component code is required.");
        if (input.Rate < 0m)
            throw new InvalidOperationException("Remuneration rate cannot be negative.");
        if (input.EffectiveTo.HasValue && input.EffectiveTo.Value < input.EffectiveFrom)
            throw new InvalidOperationException("Effective-to date cannot be earlier than effective-from date.");

        string code = input.ComponentCode.Trim().ToUpperInvariant();
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Fetch existing active records for the same employee, job, and component
        var existing = await db.EmployeeRemunerationHistories
            .Where(h => h.OrganisationId == organisationId &&
                        h.JobId == input.JobId &&
                        h.ComponentCode == code &&
                        h.IsActive)
            .OrderBy(h => h.EffectiveFrom)
            .ToListAsync(ct);

        // Non-destructive effective-dating:
        // If an open-ended record starts before input.EffectiveFrom, close it on EffectiveFrom - 1 day.
        // Prevent conflicting overlapping active periods that cannot be cleanly closed.
        foreach (var prev in existing)
        {
            if (prev.EffectiveFrom < input.EffectiveFrom && (!prev.EffectiveTo.HasValue || prev.EffectiveTo.Value >= input.EffectiveFrom))
            {
                if (!prev.EffectiveTo.HasValue)
                {
                    prev.EffectiveTo = input.EffectiveFrom.AddDays(-1);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Conflicting active remuneration period exists for component '{code}' on Job #{input.JobId} ({prev.EffectiveFrom:yyyy-MM-dd} to {prev.EffectiveTo:yyyy-MM-dd}).");
                }
            }
            else if (prev.EffectiveFrom >= input.EffectiveFrom &&
                     (!input.EffectiveTo.HasValue || prev.EffectiveFrom <= input.EffectiveTo.Value))
            {
                throw new InvalidOperationException(
                    $"Conflicting active remuneration period exists starting {prev.EffectiveFrom:yyyy-MM-dd} for component '{code}' on Job #{input.JobId}. Historical records cannot be overwritten.");
            }
        }

        var entity = new EmployeeRemunerationHistory
        {
            OrganisationId = organisationId,
            DivisionStructureId = input.DivisionStructureId,
            IndividualId = input.IndividualId,
            JobId = input.JobId,
            PositionId = input.PositionId,
            PositionMatrixId = input.PositionMatrixId,
            JobMatrixId = input.JobMatrixId,
            StepNumber = input.StepNumber,
            GradeCode = input.GradeCode,
            ComponentCode = code,
            ComponentName = string.IsNullOrWhiteSpace(input.ComponentName) ? code : input.ComponentName.Trim(),
            ComponentType = input.ComponentType,
            Rate = input.Rate,
            RateType = input.RateType,
            IsPensionable = input.IsPensionable,
            IsTaxable = input.IsTaxable,
            IsProratable = input.IsProratable,
            EffectiveFrom = input.EffectiveFrom,
            EffectiveTo = input.EffectiveTo,
            IsActive = true,
            SourceType = input.SourceType,
            SourceReference = input.SourceReference,
            SourceEntityId = input.SourceEntityId,
            Remarks = input.Remarks,
            CreatedByUserId = actorUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.EmployeeRemunerationHistories.Add(entity);

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = organisationId,
            UserId = actorUserId,
            ActionType = "RECORD_REMUNERATION_HISTORY",
            NewState = $"{code}={input.Rate:F2} from {input.EffectiveFrom:yyyy-MM-dd}",
            Description = $"Recorded remuneration history for Individual #{input.IndividualId}, Job #{input.JobId}, Component {code} ({input.SourceType}).",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);

        _logger.LogInformation("Recorded remuneration history {Id} for Org {Org}, Individual {Ind}, Job {Job}, Component {Code}",
            entity.EmployeeRemunerationHistoryId, organisationId, input.IndividualId, input.JobId, code);

        return new EmployeeRemunerationHistoryDto(
            entity.EmployeeRemunerationHistoryId,
            entity.OrganisationId,
            entity.DivisionStructureId,
            entity.IndividualId,
            $"Staff #{entity.IndividualId}",
            $"EMP-{entity.IndividualId}",
            entity.JobId,
            entity.PositionId,
            entity.PositionMatrixId,
            entity.JobMatrixId,
            entity.StepNumber,
            entity.GradeCode,
            entity.ComponentCode,
            entity.ComponentName,
            entity.ComponentType,
            entity.Rate,
            entity.RateType,
            entity.CurrencyTypeId,
            entity.IsPensionable,
            entity.IsTaxable,
            entity.IsProratable,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.IsActive,
            entity.SourceType,
            entity.SourceReference,
            entity.Remarks
        );
    }

    public async Task<List<EmployeeRemunerationHistory>> GetEffectiveRemunerationForRangeAsync(
        int organisationId, int individualId, int jobId, string componentCode, DateOnly rangeStart, DateOnly rangeEnd, CancellationToken ct = default)
    {
        string code = componentCode.Trim().ToUpperInvariant();
        await using var db = await _factory.CreateDbContextAsync(ct);

        return await db.EmployeeRemunerationHistories
            .AsNoTracking()
            .Where(h => h.OrganisationId == organisationId &&
                        h.IndividualId == individualId &&
                        h.JobId == jobId &&
                        h.ComponentCode == code &&
                        h.IsActive &&
                        h.EffectiveFrom <= rangeEnd &&
                        (!h.EffectiveTo.HasValue || h.EffectiveTo.Value >= rangeStart))
            .OrderBy(h => h.EffectiveFrom)
            .ToListAsync(ct);
    }
}
