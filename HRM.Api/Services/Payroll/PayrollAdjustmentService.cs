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

public sealed class PayrollAdjustmentService : IPayrollAdjustmentService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IPayComponentPeriodResolver _periodResolver;
    private readonly ILogger<PayrollAdjustmentService> _logger;

    public PayrollAdjustmentService(
        IDbContextFactory<HrmTeContext> factory,
        IPayComponentPeriodResolver periodResolver,
        ILogger<PayrollAdjustmentService> logger)
    {
        _factory = factory;
        _periodResolver = periodResolver;
        _logger = logger;
    }

    public async Task<List<PayrollAdjustmentDto>> GetAdjustmentsAsync(int organisationId, PayrollAdjustmentFilter filter, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.PayrollAdjustments
            .AsNoTracking()
            .Include(a => a.Details)
            .Include(a => a.Approvals)
            .Where(a => a.OrganisationId == organisationId);

        if (filter.DivisionStructureId.HasValue)
            query = query.Where(a => a.DivisionStructureId == filter.DivisionStructureId.Value);
        if (filter.IndividualId.HasValue)
            query = query.Where(a => a.IndividualId == filter.IndividualId.Value);
        if (filter.PayrollPeriodId.HasValue)
            query = query.Where(a => a.TargetPayrollPeriodId == filter.PayrollPeriodId.Value || a.OriginalPayrollPeriodId == filter.PayrollPeriodId.Value);
        if (!string.IsNullOrWhiteSpace(filter.ComponentCode))
            query = query.Where(a => a.ComponentCode == filter.ComponentCode.Trim());
        if (filter.OriginType.HasValue)
            query = query.Where(a => a.OriginType == filter.OriginType.Value);
        if (filter.Status.HasValue)
            query = query.Where(a => a.Status == filter.Status.Value);

        var rows = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .ThenByDescending(a => a.PayrollAdjustmentId)
            .ToListAsync(ct);

        var empMeta = await LoadEmployeeMetadataAsync(db, rows.Select(r => r.IndividualId).Distinct().ToList(), ct);

        var dtos = rows.Select(r =>
        {
            var meta = empMeta.GetValueOrDefault(r.IndividualId, new EmployeeMeta($"Staff #{r.IndividualId}", $"EMP-{r.IndividualId}", "General", "Employee"));
            return MapToDto(r, meta.Name, meta.EmpNo, meta.Dept, meta.Position);
        }).ToList();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string s = filter.Search.Trim();
            dtos = dtos.Where(d =>
                d.EmployeeName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                d.EmployeeNumber.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                d.ComponentCode.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                d.Description.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                (d.AdjustmentCode?.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return dtos;
    }

    public async Task<PayrollAdjustmentDto?> GetAdjustmentByIdAsync(int organisationId, int adjustmentId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.PayrollAdjustments
            .AsNoTracking()
            .Include(a => a.Details)
            .Include(a => a.Approvals)
            .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.PayrollAdjustmentId == adjustmentId, ct);

        if (entity == null) return null;

        var meta = (await LoadEmployeeMetadataAsync(db, [entity.IndividualId], ct))
            .GetValueOrDefault(entity.IndividualId, new EmployeeMeta($"Staff #{entity.IndividualId}", $"EMP-{entity.IndividualId}", "General", "Employee"));

        return MapToDto(entity, meta.Name, meta.EmpNo, meta.Dept, meta.Position);
    }

    public async Task<List<PayrollAdjustmentDirectoryEmployeeDto>> GetEmployeeDirectoryAsync(
        int organisationId, int? payrollPeriodId = null, string? search = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var query = db.PayrollAdjustments
            .AsNoTracking()
            .Where(a => a.OrganisationId == organisationId);

        if (payrollPeriodId.HasValue)
            query = query.Where(a => a.TargetPayrollPeriodId == payrollPeriodId.Value || a.OriginalPayrollPeriodId == payrollPeriodId.Value);

        var grouped = await query
            .GroupBy(a => new { a.IndividualId, a.JobId })
            .Select(g => new
            {
                g.Key.IndividualId,
                g.Key.JobId,
                PendingCount = g.Count(x => x.Status == PayrollAdjustmentStatus.Draft ||
                                            x.Status == PayrollAdjustmentStatus.Submitted ||
                                            x.Status == PayrollAdjustmentStatus.UnderReview ||
                                            x.Status == PayrollAdjustmentStatus.Verified),
                ApprovedCount = g.Count(x => x.Status == PayrollAdjustmentStatus.Approved ||
                                             x.Status == PayrollAdjustmentStatus.AppliedToPayroll ||
                                             x.Status == PayrollAdjustmentStatus.Finalised),
                NetTotal = g.Where(x => x.Status != PayrollAdjustmentStatus.Cancelled && x.Status != PayrollAdjustmentStatus.Rejected)
                            .Sum(x => x.IsAddition ? x.Amount : -x.Amount)
            })
            .ToListAsync(ct);

        var meta = await LoadEmployeeMetadataAsync(db, grouped.Select(g => g.IndividualId).Distinct().ToList(), ct);

        var list = grouped.Select(g =>
        {
            var m = meta.GetValueOrDefault(g.IndividualId, new EmployeeMeta($"Staff #{g.IndividualId}", $"EMP-{g.IndividualId}", "General", "Employee"));
            return new PayrollAdjustmentDirectoryEmployeeDto(
                g.IndividualId, g.JobId, m.EmpNo, m.Name, m.Dept, m.Position, g.PendingCount, g.ApprovedCount, g.NetTotal);
        }).OrderBy(x => x.EmployeeName).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.Trim();
            list = list.Where(x =>
                x.EmployeeName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                x.EmployeeNumber.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                x.DepartmentName.Contains(s, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return list;
    }

    public Task<PayrollAdjustmentDto> SubmitAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default)
        => TransitionAsync(organisationId, adjustmentId, actorUserId, "Submitted",
            allowedFrom: [PayrollAdjustmentStatus.Draft, PayrollAdjustmentStatus.ReturnedForCorrection],
            toStatus: PayrollAdjustmentStatus.Submitted,
            comment: comment,
            onTransition: (adj, uid) =>
            {
                adj.SubmittedByUserId = uid;
                adj.SubmittedAtUtc = DateTime.UtcNow;
            }, ct: ct);

    public Task<PayrollAdjustmentDto> MoveToUnderReviewAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default)
        => TransitionAsync(organisationId, adjustmentId, actorUserId, "UnderReview",
            allowedFrom: [PayrollAdjustmentStatus.Submitted],
            toStatus: PayrollAdjustmentStatus.UnderReview,
            comment: comment, ct: ct);

    public Task<PayrollAdjustmentDto> ReturnForCorrectionAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A return reason is required.");
        return TransitionAsync(organisationId, adjustmentId, actorUserId, "Returned",
            allowedFrom: [PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.UnderReview, PayrollAdjustmentStatus.Verified],
            toStatus: PayrollAdjustmentStatus.ReturnedForCorrection,
            comment: reason, ct: ct);
    }

    public Task<PayrollAdjustmentDto> VerifyAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, CancellationToken ct = default)
        => TransitionAsync(organisationId, adjustmentId, actorUserId, "Verified",
            allowedFrom: [PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.UnderReview],
            toStatus: PayrollAdjustmentStatus.Verified,
            comment: comment,
            enforceMakerChecker: true,
            onTransition: (adj, uid) =>
            {
                adj.VerifiedByUserId = uid;
                adj.VerifiedAtUtc = DateTime.UtcNow;
            }, ct: ct);

    public Task<PayrollAdjustmentDto> ApproveAsync(int organisationId, int adjustmentId, int actorUserId, string? comment = null, bool canOverridePolicy = false, CancellationToken ct = default)
        => TransitionAsync(organisationId, adjustmentId, actorUserId, "Approved",
            allowedFrom: [PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.UnderReview, PayrollAdjustmentStatus.Verified, PayrollAdjustmentStatus.Deferred],
            toStatus: PayrollAdjustmentStatus.Approved,
            comment: comment,
            enforceMakerChecker: true,
            onTransition: (adj, uid) =>
            {
                if (adj.PolicyOverrideRequested && !canOverridePolicy)
                    throw new UnauthorizedAccessException("This adjustment requests a policy override and requires an authorised policy-override approver.");
                if (adj.RiskLevel >= AdjustmentRiskLevel.Major && adj.VerifiedByUserId == null)
                    throw new InvalidOperationException("Major or critical adjustments must be verified before final approval.");
                if (adj.RiskLevel >= AdjustmentRiskLevel.Major && adj.VerifiedByUserId == uid)
                    throw new InvalidOperationException("Maker-checker separation: the verifier of a major adjustment cannot also grant final approval.");

                adj.ApprovedByUserId = uid;
                adj.ApprovedAtUtc = DateTime.UtcNow;
                if (adj.PolicyOverrideRequested)
                    adj.PolicyOverrideApprovedByUserId = uid;
            }, ct: ct);

    public Task<PayrollAdjustmentDto> RejectAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A rejection reason is required.");
        return TransitionAsync(organisationId, adjustmentId, actorUserId, "Rejected",
            allowedFrom: [PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.UnderReview, PayrollAdjustmentStatus.Verified],
            toStatus: PayrollAdjustmentStatus.Rejected,
            comment: reason,
            onTransition: (adj, uid) =>
            {
                adj.RejectedByUserId = uid;
                adj.RejectedAtUtc = DateTime.UtcNow;
                adj.RejectionReason = reason.Trim();
            }, ct: ct);
    }

    public async Task<PayrollAdjustmentDto> DeferAsync(int organisationId, int adjustmentId, int newTargetPeriodId, int actorUserId, string? comment = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var period = await db.PayrollPeriods.AsNoTracking()
            .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayrollPeriodId == newTargetPeriodId, ct)
            ?? throw new InvalidOperationException("New target payroll period not found.");

        if (period.PeriodStatus is PayrollPeriodStatus.Locked or PayrollPeriodStatus.Closed or PayrollPeriodStatus.Archived)
            throw new InvalidOperationException("Cannot defer adjustment into a locked or closed payroll period.");

        return await TransitionAsync(organisationId, adjustmentId, actorUserId, "Deferred",
            allowedFrom: [PayrollAdjustmentStatus.Draft, PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.Verified, PayrollAdjustmentStatus.Approved],
            toStatus: PayrollAdjustmentStatus.Deferred,
            comment: comment ?? $"Deferred to period {period.PeriodYear}-{period.PeriodMonth:D2}",
            onTransition: (adj, _) =>
            {
                adj.TargetPayrollPeriodId = newTargetPeriodId;
                adj.PayrollRunId = null;
            }, ct: ct);
    }

    public Task<PayrollAdjustmentDto> CancelAsync(int organisationId, int adjustmentId, int actorUserId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A cancellation reason is required.");
        return TransitionAsync(organisationId, adjustmentId, actorUserId, "Cancelled",
            allowedFrom: [PayrollAdjustmentStatus.Draft, PayrollAdjustmentStatus.Submitted, PayrollAdjustmentStatus.ReturnedForCorrection, PayrollAdjustmentStatus.Deferred],
            toStatus: PayrollAdjustmentStatus.Cancelled,
            comment: reason, ct: ct);
    }

    public async Task<PayrollAdjustmentDto> ReverseFinalisedAsync(
        int organisationId, int adjustmentId, int targetPayrollPeriodId, int actorUserId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A reversal reason is required.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        var original = await db.PayrollAdjustments
            .Include(a => a.Approvals)
            .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.PayrollAdjustmentId == adjustmentId, ct)
            ?? throw new InvalidOperationException("Payroll adjustment not found in this organisation.");

        if (original.Status is not (PayrollAdjustmentStatus.Finalised or PayrollAdjustmentStatus.AppliedToPayroll))
            throw new InvalidOperationException("Only applied or finalised adjustments can be reversed via a linked reversal transaction.");

        string revKey = $"REV_ADJ:{organisationId}:{adjustmentId}";
        if (await db.PayrollAdjustments.AnyAsync(a => a.OrganisationId == organisationId && a.IdempotencyKey == revKey, ct))
            throw new InvalidOperationException("A reversal transaction already exists for this adjustment.");

        // Mark original as Reversed (without deleting or mutating its original amount)
        var fromStatus = original.Status;
        original.Status = PayrollAdjustmentStatus.Reversed;
        original.ReversedByUserId = actorUserId;
        original.ReversedAtUtc = DateTime.UtcNow;
        original.UpdatedAtUtc = DateTime.UtcNow;
        original.Approvals.Add(new PayrollAdjustmentApproval
        {
            OrganisationId = organisationId,
            ApprovalStep = original.Approvals.Count + 1,
            Action = "Reversed",
            FromStatus = fromStatus,
            ToStatus = PayrollAdjustmentStatus.Reversed,
            ActorUserId = actorUserId,
            Comment = reason.Trim(),
            ActionAtUtc = DateTime.UtcNow
        });

        // Create linked contra/reversal adjustment
        bool contraIsAddition = !original.IsAddition;
        decimal contraSigned = contraIsAddition ? original.Amount : -original.Amount;

        var reversal = new PayrollAdjustment
        {
            OrganisationId = organisationId,
            DivisionStructureId = original.DivisionStructureId,
            JobId = original.JobId,
            IndividualId = original.IndividualId,
            AdjustmentCode = $"REV-{original.AdjustmentCode ?? original.PayrollAdjustmentId.ToString()}",
            ComponentCode = original.ComponentCode,
            Description = $"Reversal of {original.Description}",
            OriginType = AdjustmentOriginType.Reversal,
            Direction = contraIsAddition ? AdjustmentDirection.Addition : AdjustmentDirection.DeductionRecovery,
            IsAddition = contraIsAddition,
            CalculationMethod = AdjustmentCalculationMethod.FullReversal,
            Strategy = original.Strategy,
            Status = PayrollAdjustmentStatus.Submitted,
            OriginalPayrollPeriodId = original.TargetPayrollPeriodId ?? original.OriginalPayrollPeriodId,
            TargetPayrollPeriodId = targetPayrollPeriodId,
            EffectiveFrom = original.EffectiveFrom,
            EffectiveTo = original.EffectiveTo,
            Rate = original.Amount,
            Quantity = 1m,
            Amount = original.Amount,
            OriginalCalculatedAmount = contraSigned,
            ManualAdjustmentAmount = 0m,
            FinalPayableAmount = contraSigned,
            IsTaxable = original.IsTaxable,
            IsPensionable = original.IsPensionable,
            ReasonText = reason.Trim(),
            Remarks = $"Linked reversal of Adjustment #{original.PayrollAdjustmentId}",
            OriginalAdjustmentId = original.PayrollAdjustmentId,
            IdempotencyKey = revKey,
            RiskLevel = original.RiskLevel,
            PolicyVersion = original.PolicyVersion,
            CreatedByUserId = actorUserId,
            SubmittedByUserId = actorUserId,
            SubmittedAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.PayrollAdjustments.Add(reversal);

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = organisationId,
            PayrollRunId = original.PayrollRunId,
            UserId = actorUserId,
            ActionType = "REVERSE_ADJUSTMENT",
            OldState = fromStatus.ToString(),
            NewState = PayrollAdjustmentStatus.Reversed.ToString(),
            Description = $"Created linked reversal for Adjustment #{original.PayrollAdjustmentId}: {reason.Trim()}",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);

        return MapToDto(reversal, $"Staff #{reversal.IndividualId}", $"EMP-{reversal.IndividualId}", "General", "Employee");
    }

    public async Task<int> BatchVerifyAsync(int organisationId, IReadOnlyList<int> adjustmentIds, int actorUserId, string? comment = null, CancellationToken ct = default)
    {
        int count = 0;
        foreach (var id in adjustmentIds.Distinct())
        {
            await VerifyAsync(organisationId, id, actorUserId, comment, ct);
            count++;
        }
        return count;
    }

    public async Task<int> BatchApproveAsync(int organisationId, IReadOnlyList<int> adjustmentIds, int actorUserId, string? comment = null, bool canOverridePolicy = false, CancellationToken ct = default)
    {
        int count = 0;
        foreach (var id in adjustmentIds.Distinct())
        {
            await ApproveAsync(organisationId, id, actorUserId, comment, canOverridePolicy, ct);
            count++;
        }
        return count;
    }

    public async Task<List<PayComponentPeriodPolicyDto>> GetPeriodPoliciesAsync(int organisationId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.PayComponentPeriodPolicies.AsNoTracking()
            .Where(p => p.OrganisationId == organisationId)
            .OrderBy(p => p.ComponentCode).ThenByDescending(p => p.EffectiveFrom)
            .ToListAsync(ct);

        return rows.Select(MapPeriodPolicy).ToList();
    }

    public async Task<PayComponentPeriodPolicyDto> SavePeriodPolicyAsync(int organisationId, SavePayComponentPeriodPolicyInput input, int actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.ComponentCode))
            throw new InvalidOperationException("Component code is required.");

        var candidate = new PayComponentPeriodPolicy
        {
            OrganisationId = organisationId,
            ComponentCode = input.ComponentCode.Trim().ToUpperInvariant(),
            PolicyName = string.IsNullOrWhiteSpace(input.PolicyName) ? $"{input.ComponentCode} Period Policy" : input.PolicyName.Trim(),
            PeriodType = input.PeriodType,
            StartDayOfMonth = input.StartDayOfMonth,
            EndDayOfMonth = input.EndDayOfMonth,
            StartMonthOffset = input.StartMonthOffset,
            EndMonthOffset = input.EndMonthOffset,
            CutoffDayOfMonth = input.CutoffDayOfMonth,
            CutoffMonthOffset = input.CutoffMonthOffset,
            AdjustmentPeriodMonthOffset = input.AdjustmentPeriodMonthOffset,
            BoundaryInclusivity = input.BoundaryInclusivity,
            UseActualAttendanceRecords = input.UseActualAttendanceRecords,
            ValidateContiguousPeriods = input.ValidateContiguousPeriods,
            EffectiveFrom = input.EffectiveFrom,
            EffectiveTo = input.EffectiveTo,
            IsActive = input.IsActive,
            PolicyVersion = string.IsNullOrWhiteSpace(input.PolicyVersion) ? "1.0" : input.PolicyVersion.Trim(),
            CreatedByUserId = actorUserId
        };

        if (candidate.ValidateContiguousPeriods)
        {
            var validation = _periodResolver.ValidateSuccessivePeriods(candidate, input.EffectiveFrom.Year, input.EffectiveFrom.Month);
            if (!validation.IsValid)
                throw new InvalidOperationException($"Period policy validation failed: {validation.ErrorMessage}");
        }

        await using var db = await _factory.CreateDbContextAsync(ct);
        PayComponentPeriodPolicy entity;
        if (input.PayComponentPeriodPolicyId is > 0)
        {
            entity = await db.PayComponentPeriodPolicies
                .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayComponentPeriodPolicyId == input.PayComponentPeriodPolicyId.Value, ct)
                ?? throw new InvalidOperationException("Period policy not found.");
            entity.PolicyName = candidate.PolicyName;
            entity.PeriodType = candidate.PeriodType;
            entity.StartDayOfMonth = candidate.StartDayOfMonth;
            entity.EndDayOfMonth = candidate.EndDayOfMonth;
            entity.StartMonthOffset = candidate.StartMonthOffset;
            entity.EndMonthOffset = candidate.EndMonthOffset;
            entity.CutoffDayOfMonth = candidate.CutoffDayOfMonth;
            entity.CutoffMonthOffset = candidate.CutoffMonthOffset;
            entity.AdjustmentPeriodMonthOffset = candidate.AdjustmentPeriodMonthOffset;
            entity.BoundaryInclusivity = candidate.BoundaryInclusivity;
            entity.UseActualAttendanceRecords = candidate.UseActualAttendanceRecords;
            entity.ValidateContiguousPeriods = candidate.ValidateContiguousPeriods;
            entity.EffectiveFrom = candidate.EffectiveFrom;
            entity.EffectiveTo = candidate.EffectiveTo;
            entity.IsActive = candidate.IsActive;
            entity.PolicyVersion = candidate.PolicyVersion;
            entity.UpdatedAtUtc = DateTime.UtcNow;
        }
        else
        {
            entity = candidate;
            db.PayComponentPeriodPolicies.Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return MapPeriodPolicy(entity);
    }

    public async Task<List<PayComponentPolicyDto>> GetComponentPoliciesAsync(int organisationId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.PayComponentPolicies.AsNoTracking()
            .Where(p => p.OrganisationId == organisationId)
            .OrderBy(p => p.ComponentCode).ThenByDescending(p => p.EffectiveFrom)
            .ToListAsync(ct);

        return rows.Select(MapComponentPolicy).ToList();
    }

    public async Task<PayComponentPolicyDto> SaveComponentPolicyAsync(int organisationId, SavePayComponentPolicyInput input, int actorUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.ComponentCode))
            throw new InvalidOperationException("Component code is required.");

        await using var db = await _factory.CreateDbContextAsync(ct);
        PayComponentPolicy entity;
        if (input.PayComponentPolicyId is > 0)
        {
            entity = await db.PayComponentPolicies
                .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayComponentPolicyId == input.PayComponentPolicyId.Value, ct)
                ?? throw new InvalidOperationException("Component policy not found.");
        }
        else
        {
            entity = new PayComponentPolicy
            {
                OrganisationId = organisationId,
                CreatedByUserId = actorUserId,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.PayComponentPolicies.Add(entity);
        }

        entity.ComponentCode = input.ComponentCode.Trim().ToUpperInvariant();
        entity.ComponentName = string.IsNullOrWhiteSpace(input.ComponentName) ? entity.ComponentCode : input.ComponentName.Trim();
        entity.ComponentType = input.ComponentType;
        entity.DefaultCalculationMethod = input.DefaultCalculationMethod;
        entity.DefaultSalaryStrategy = input.DefaultSalaryStrategy;
        entity.IsPensionable = input.IsPensionable;
        entity.IsTaxable = input.IsTaxable;
        entity.IsProratable = input.IsProratable;
        entity.IsAttendanceBased = input.IsAttendanceBased;
        entity.AllowManualAdjustment = input.AllowManualAdjustment;
        entity.AllowPolicyOverride = input.AllowPolicyOverride;
        entity.MinorAdjustmentThreshold = input.MinorAdjustmentThreshold;
        entity.MajorAdjustmentThreshold = input.MajorAdjustmentThreshold;
        entity.RequireSecondApprovalAboveMajor = input.RequireSecondApprovalAboveMajor;
        entity.RoundingMode = input.RoundingMode;
        entity.RoundingPrecision = Math.Clamp(input.RoundingPrecision, 0, 4);
        entity.EffectiveFrom = input.EffectiveFrom;
        entity.EffectiveTo = input.EffectiveTo;
        entity.IsActive = input.IsActive;
        entity.PolicyVersion = string.IsNullOrWhiteSpace(input.PolicyVersion) ? "1.0" : input.PolicyVersion.Trim();
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapComponentPolicy(entity);
    }

    public async Task<List<AdjustmentReasonDto>> GetReasonsAsync(int organisationId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.AdjustmentReasons.AsNoTracking()
            .Where(r => r.OrganisationId == organisationId)
            .OrderBy(r => r.ReasonName)
            .ToListAsync(ct);

        return rows.Select(r => new AdjustmentReasonDto(
            r.AdjustmentReasonId, r.OrganisationId, r.ReasonCode, r.ReasonName, r.Description,
            r.ApplicableOrigin, r.DefaultRiskLevel, r.RequiresSupportingDocument, r.RequiresSecondApproval, r.IsActive)).ToList();
    }

    public async Task<AdjustmentReasonDto> SaveReasonAsync(int organisationId, SaveAdjustmentReasonInput input, int actorUserId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        AdjustmentReason entity;
        if (input.AdjustmentReasonId is > 0)
        {
            entity = await db.AdjustmentReasons
                .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.AdjustmentReasonId == input.AdjustmentReasonId.Value, ct)
                ?? throw new InvalidOperationException("Adjustment reason not found.");
        }
        else
        {
            entity = new AdjustmentReason { OrganisationId = organisationId, CreatedAtUtc = DateTime.UtcNow };
            db.AdjustmentReasons.Add(entity);
        }

        entity.ReasonCode = input.ReasonCode.Trim().ToUpperInvariant();
        entity.ReasonName = input.ReasonName.Trim();
        entity.Description = input.Description;
        entity.ApplicableOrigin = input.ApplicableOrigin;
        entity.DefaultRiskLevel = input.DefaultRiskLevel;
        entity.RequiresSupportingDocument = input.RequiresSupportingDocument;
        entity.RequiresSecondApproval = input.RequiresSecondApproval;
        entity.IsActive = input.IsActive;

        await db.SaveChangesAsync(ct);
        return new AdjustmentReasonDto(
            entity.AdjustmentReasonId, entity.OrganisationId, entity.ReasonCode, entity.ReasonName, entity.Description,
            entity.ApplicableOrigin, entity.DefaultRiskLevel, entity.RequiresSupportingDocument, entity.RequiresSecondApproval, entity.IsActive);
    }

    private async Task<PayrollAdjustmentDto> TransitionAsync(
        int organisationId,
        int adjustmentId,
        int actorUserId,
        string actionName,
        PayrollAdjustmentStatus[] allowedFrom,
        PayrollAdjustmentStatus toStatus,
        string? comment,
        bool enforceMakerChecker = false,
        Action<PayrollAdjustment, int>? onTransition = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var adj = await db.PayrollAdjustments
            .Include(a => a.Details)
            .Include(a => a.Approvals)
            .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.PayrollAdjustmentId == adjustmentId, ct)
            ?? throw new InvalidOperationException("Payroll adjustment not found in this organisation.");

        if (adj.Status == PayrollAdjustmentStatus.Finalised)
            throw new InvalidOperationException("Finalised payroll adjustments are immutable and cannot be modified. Use a linked reversal transaction instead.");

        if (!allowedFrom.Contains(adj.Status))
            throw new InvalidOperationException($"Cannot perform '{actionName}' on an adjustment in state '{adj.Status}'.");

        if (enforceMakerChecker && (adj.CreatedByUserId == actorUserId || adj.SubmittedByUserId == actorUserId))
            throw new InvalidOperationException("Maker-checker violation: the creator or submitter of a payroll adjustment cannot verify or approve it.");

        var fromStatus = adj.Status;
        onTransition?.Invoke(adj, actorUserId);

        adj.Status = toStatus;
        adj.UpdatedAtUtc = DateTime.UtcNow;

        adj.Approvals.Add(new PayrollAdjustmentApproval
        {
            OrganisationId = organisationId,
            ApprovalStep = adj.Approvals.Count + 1,
            Action = actionName,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ActorUserId = actorUserId,
            Comment = comment,
            ActionAtUtc = DateTime.UtcNow
        });

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = organisationId,
            PayrollRunId = adj.PayrollRunId,
            UserId = actorUserId,
            ActionType = $"ADJUSTMENT_{actionName.ToUpperInvariant()}",
            OldState = fromStatus.ToString(),
            NewState = toStatus.ToString(),
            Description = comment ?? $"Adjustment #{adj.PayrollAdjustmentId} transitioned to {toStatus}",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        _logger.LogInformation("Adjustment {AdjId} transitioned {From} -> {To} by user {User}", adjustmentId, fromStatus, toStatus, actorUserId);

        var meta = (await LoadEmployeeMetadataAsync(db, [adj.IndividualId], ct))
            .GetValueOrDefault(adj.IndividualId, new EmployeeMeta($"Staff #{adj.IndividualId}", $"EMP-{adj.IndividualId}", "General", "Employee"));

        return MapToDto(adj, meta.Name, meta.EmpNo, meta.Dept, meta.Position);
    }

    private readonly record struct EmployeeMeta(string Name, string EmpNo, string Dept, string Position);

    private static async Task<Dictionary<int, EmployeeMeta>> LoadEmployeeMetadataAsync(
        HrmTeContext db, List<int> individualIds, CancellationToken ct)
    {
        var result = new Dictionary<int, EmployeeMeta>();
        if (individualIds.Count == 0) return result;

        var inds = await db.Individuals.AsNoTracking()
            .Where(i => individualIds.Contains(i.BusinessEntityId))
            .Select(i => new { i.BusinessEntityId, Name = (i.FirstNameEnglish + " " + i.LastNameEnglish).Trim() })
            .ToListAsync(ct);

        var staffs = await db.Staffs.AsNoTracking()
            .Where(s => individualIds.Contains(s.IndividualId))
            .Select(s => new { s.IndividualId, s.EmployeeNumber })
            .ToDictionaryAsync(s => s.IndividualId, s => s.EmployeeNumber, ct);

        foreach (var ind in inds)
        {
            result[ind.BusinessEntityId] = new EmployeeMeta(
                string.IsNullOrWhiteSpace(ind.Name) ? $"Staff #{ind.BusinessEntityId}" : ind.Name,
                staffs.GetValueOrDefault(ind.BusinessEntityId) ?? $"EMP-{ind.BusinessEntityId}",
                "General",
                "Employee");
        }

        return result;
    }

    internal static PayrollAdjustmentDto MapToDto(PayrollAdjustment a, string empName, string empNo, string dept, string position)
    {
        decimal signed = a.IsAddition ? a.Amount : -a.Amount;
        return new PayrollAdjustmentDto(
            a.PayrollAdjustmentId,
            a.OrganisationId,
            a.DivisionStructureId,
            a.JobId,
            a.IndividualId,
            empNo,
            empName,
            dept,
            position,
            a.PayrollRunId,
            a.OriginalPayrollPeriodId,
            a.TargetPayrollPeriodId,
            a.AdjustmentCode,
            a.ComponentCode,
            a.Description,
            a.OriginType,
            a.Direction,
            a.CalculationMethod,
            a.Strategy,
            a.Status,
            a.EffectiveFrom,
            a.EffectiveTo,
            a.Rate,
            a.Quantity,
            a.OriginalCalculatedAmount,
            a.ManualAdjustmentAmount,
            a.FinalPayableAmount != 0m ? a.FinalPayableAmount : signed,
            signed,
            a.IsAddition,
            a.IsTaxable,
            a.IsPensionable,
            a.PolicyOverrideRequested,
            a.AdjustmentReasonId,
            a.ReasonText,
            a.Remarks,
            a.SupportingDocumentRef,
            a.OriginalPayrollLineId,
            a.OriginalAdjustmentId,
            a.RemunerationRevisionId,
            a.RiskLevel,
            a.PolicyVersion,
            a.CreatedByUserId,
            a.VerifiedByUserId,
            a.ApprovedByUserId,
            a.CreatedAtUtc,
            a.ApprovedAtUtc,
            a.Details.OrderBy(d => d.SegmentOrder).Select(d => new PayrollAdjustmentDetailDto(
                d.PayrollAdjustmentDetailId, d.SegmentOrder, d.SegmentStart, d.SegmentEnd,
                d.PeriodTotalDays, d.SegmentDays, d.EligibleAttendedDays,
                d.PreviousRate, d.RevisedRate, d.PreviousEntitlement, d.RevisedEntitlement,
                d.PreviouslyRecognisedAmount, d.SegmentAdjustmentAmount, d.PensionDelta, d.TaxDelta,
                d.FormulaDescription, d.PolicyVersion)).ToList(),
            a.Approvals.OrderBy(ap => ap.ActionAtUtc).Select(ap => new PayrollAdjustmentApprovalDto(
                ap.PayrollAdjustmentApprovalId, ap.ApprovalStep, ap.Action, ap.FromStatus, ap.ToStatus,
                ap.ActorUserId, ap.ActorName, ap.Comment, ap.ActionAtUtc)).ToList()
        );
    }

    private static PayComponentPeriodPolicyDto MapPeriodPolicy(PayComponentPeriodPolicy p) => new(
        p.PayComponentPeriodPolicyId, p.OrganisationId, p.ComponentCode, p.PolicyName, p.PeriodType,
        p.StartDayOfMonth, p.EndDayOfMonth, p.StartMonthOffset, p.EndMonthOffset,
        p.CutoffDayOfMonth, p.CutoffMonthOffset, p.AdjustmentPeriodMonthOffset,
        p.BoundaryInclusivity, p.UseActualAttendanceRecords, p.ValidateContiguousPeriods,
        p.EffectiveFrom, p.EffectiveTo, p.IsActive, p.PolicyVersion);

    private static PayComponentPolicyDto MapComponentPolicy(PayComponentPolicy p) => new(
        p.PayComponentPolicyId, p.OrganisationId, p.ComponentCode, p.ComponentName, p.ComponentType,
        p.DefaultCalculationMethod, p.DefaultSalaryStrategy, p.IsPensionable, p.IsTaxable, p.IsProratable,
        p.IsAttendanceBased, p.AllowManualAdjustment, p.AllowPolicyOverride,
        p.MinorAdjustmentThreshold, p.MajorAdjustmentThreshold, p.RequireSecondApprovalAboveMajor,
        p.RoundingMode, p.RoundingPrecision, p.EffectiveFrom, p.EffectiveTo, p.IsActive, p.PolicyVersion);
}
