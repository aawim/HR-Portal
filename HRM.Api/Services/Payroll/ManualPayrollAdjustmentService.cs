using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Services.Payroll;

public sealed class ManualPayrollAdjustmentService : IManualPayrollAdjustmentService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IPayrollAdjustmentCalculator _calculator;
    private readonly ILogger<ManualPayrollAdjustmentService> _logger;

    public ManualPayrollAdjustmentService(
        IDbContextFactory<HrmTeContext> factory,
        IPayrollAdjustmentCalculator calculator,
        ILogger<ManualPayrollAdjustmentService> logger)
    {
        _factory = factory;
        _calculator = calculator;
        _logger = logger;
    }

    public async Task<ManualAdjustmentPreviewResult> PreviewAsync(
        int organisationId, CreateManualAdjustmentInput input, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        string code = input.ComponentCode.Trim().ToUpperInvariant();
        var compPolicy = await db.PayComponentPolicies
            .AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.ComponentCode == code && p.IsActive)
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

        var targetPeriod = input.TargetPayrollPeriodId.HasValue
            ? await db.PayrollPeriods.AsNoTracking()
                .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayrollPeriodId == input.TargetPayrollPeriodId.Value, ct)
            : null;

        decimal originalCalculated = 0m;
        if (input.LinkedAutomaticAdjustmentId.HasValue)
        {
            var linked = await db.PayrollAdjustments.AsNoTracking()
                .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.PayrollAdjustmentId == input.LinkedAutomaticAdjustmentId.Value, ct);
            if (linked != null)
            {
                originalCalculated = linked.OriginalCalculatedAmount != 0m
                    ? linked.OriginalCalculatedAmount
                    : (linked.IsAddition ? linked.Amount : -linked.Amount);
            }
        }

        bool isPensionable = input.RequestPolicyOverride && input.OverrideIsPensionable.HasValue
            ? input.OverrideIsPensionable.Value
            : compPolicy?.IsPensionable ?? code.Equals("BASIC", StringComparison.OrdinalIgnoreCase);

        bool isTaxable = input.RequestPolicyOverride && input.OverrideIsTaxable.HasValue
            ? input.OverrideIsTaxable.Value
            : compPolicy?.IsTaxable ?? true;

        var statutoryPolicy = await PayrollStatutoryPolicyLoader.LoadAsync(
            db, organisationId, targetPeriod?.PeriodEndDate ?? DateOnly.FromDateTime(DateTime.UtcNow), ct);

        return _calculator.PreviewManualAdjustment(
            new ManualAdjustmentCalculationRequest(
                ComponentCode: code,
                Direction: input.Direction,
                CalculationMethod: input.CalculationMethod,
                Rate: input.Rate,
                Quantity: input.Quantity,
                FixedAmount: input.Amount,
                EffectiveFrom: input.EffectiveFrom,
                EffectiveTo: input.EffectiveTo,
                PeriodStart: targetPeriod?.PeriodStartDate,
                PeriodEnd: targetPeriod?.PeriodEndDate,
                OriginalCalculatedAmount: originalCalculated,
                IsPensionable: isPensionable,
                IsTaxable: isTaxable,
                EmployeePensionRate: statutoryPolicy.EmployeePensionRate,
                EmployerPensionRate: statutoryPolicy.EmployerPensionRate,
                RoundingMode: compPolicy?.RoundingMode ?? FinancialRoundingMode.AwayFromZero,
                RoundingPrecision: compPolicy?.RoundingPrecision ?? 2
            ),
            compPolicy);
    }

    public async Task<PayrollAdjustmentDto> CreateManualAdjustmentAsync(
        int organisationId, CreateManualAdjustmentInput input, int actorUserId, bool canRequestPolicyOverride = false, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.ComponentCode))
            throw new InvalidOperationException("Pay component code is required.");
        if (string.IsNullOrWhiteSpace(input.Description))
            throw new InvalidOperationException("Adjustment description is required.");
        if (input.RequestPolicyOverride && !canRequestPolicyOverride)
            throw new UnauthorizedAccessException("You are not authorised to override component pension/tax policies.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        string code = input.ComponentCode.Trim().ToUpperInvariant();
        var compPolicy = await db.PayComponentPolicies
            .AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.ComponentCode == code && p.IsActive)
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

        if (compPolicy != null && !compPolicy.AllowManualAdjustment)
            throw new InvalidOperationException($"Component '{code}' does not permit manual adjustments.");

        if (input.TargetPayrollPeriodId.HasValue)
        {
            var period = await db.PayrollPeriods.AsNoTracking()
                .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayrollPeriodId == input.TargetPayrollPeriodId.Value, ct)
                ?? throw new InvalidOperationException("Target payroll period not found.");
            if (period.PeriodStatus is PayrollPeriodStatus.Locked or PayrollPeriodStatus.Closed or PayrollPeriodStatus.Archived)
                throw new InvalidOperationException("Cannot add a manual adjustment to a locked or closed payroll period.");
        }

        if (input.AdjustmentReasonId.HasValue)
        {
            var reason = await db.AdjustmentReasons.AsNoTracking()
                .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.AdjustmentReasonId == input.AdjustmentReasonId.Value, ct);
            if (reason != null && reason.RequiresSupportingDocument && string.IsNullOrWhiteSpace(input.SupportingDocumentRef))
                throw new InvalidOperationException($"Adjustment reason '{reason.ReasonName}' requires a supporting document reference.");
        }

        // Verify job belongs to this organisation (tenant isolation)
        var job = await db.Jobs.AsNoTracking()
            .FirstOrDefaultAsync(j => j.JobId == input.JobId && j.OrganisationID == organisationId, ct);

        // Preserve original automatic calculation when layering a manual adjustment onto an automatic adjustment
        PayrollAdjustment? linkedAuto = null;
        if (input.LinkedAutomaticAdjustmentId.HasValue)
        {
            linkedAuto = await db.PayrollAdjustments
                .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.PayrollAdjustmentId == input.LinkedAutomaticAdjustmentId.Value, ct)
                ?? throw new InvalidOperationException("Linked automatic adjustment not found.");
            if (linkedAuto.Status == PayrollAdjustmentStatus.Finalised)
                throw new InvalidOperationException("Cannot attach a manual edit directly to a finalised adjustment; create a standalone or reversal adjustment instead.");
        }

        var preview = await PreviewAsync(organisationId, input, ct);
        if (preview.CalculatedManualAmount <= 0m)
            throw new InvalidOperationException("Calculated adjustment amount must be greater than zero.");

        var status = input.SubmitImmediately ? PayrollAdjustmentStatus.Submitted : PayrollAdjustmentStatus.Draft;
        bool isAddition = input.Direction == AdjustmentDirection.Addition;

        var entity = new PayrollAdjustment
        {
            OrganisationId = organisationId,
            DivisionStructureId = job?.OrganisationStructureId,
            JobId = input.JobId,
            IndividualId = input.IndividualId,
            AdjustmentCode = $"MAN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            ComponentCode = code,
            Description = input.Description.Trim(),
            OriginType = AdjustmentOriginType.ManualAdjustment,
            Direction = input.Direction,
            IsAddition = isAddition,
            CalculationMethod = input.CalculationMethod,
            Strategy = compPolicy?.DefaultSalaryStrategy ?? SalaryAdjustmentStrategy.NewSalaryPlusOldDifference,
            Status = status,
            OriginalPayrollPeriodId = input.OriginalPayrollPeriodId,
            TargetPayrollPeriodId = input.TargetPayrollPeriodId,
            EffectiveFrom = input.EffectiveFrom,
            EffectiveTo = input.EffectiveTo,
            Rate = input.Rate,
            Quantity = input.Quantity,
            Amount = preview.CalculatedManualAmount,
            // Preserve original automatic calculated amount, manual delta, and combined final payable amount
            OriginalCalculatedAmount = preview.OriginalCalculatedAmount,
            ManualAdjustmentAmount = preview.SignedManualAmount,
            FinalPayableAmount = preview.FinalPayableAmount,
            IsTaxable = preview.IsTaxable,
            IsPensionable = preview.IsPensionable,
            PolicyOverrideRequested = input.RequestPolicyOverride,
            AdjustmentReasonId = input.AdjustmentReasonId,
            ReasonText = input.ReasonText?.Trim(),
            Remarks = input.Remarks?.Trim(),
            SupportingDocumentRef = input.SupportingDocumentRef?.Trim(),
            OriginalPayrollLineId = input.OriginalPayrollLineId,
            OriginalAdjustmentId = linkedAuto?.PayrollAdjustmentId,
            RiskLevel = preview.RiskLevel,
            PolicyVersion = compPolicy?.PolicyVersion ?? "1.0",
            CreatedByUserId = actorUserId,
            SubmittedByUserId = input.SubmitImmediately ? actorUserId : null,
            SubmittedAtUtc = input.SubmitImmediately ? DateTime.UtcNow : null,
            CreatedAtUtc = DateTime.UtcNow
        };

        entity.Details.Add(new PayrollAdjustmentDetail
        {
            SegmentOrder = 1,
            SegmentStart = input.EffectiveFrom ?? DateOnly.FromDateTime(DateTime.UtcNow),
            SegmentEnd = input.EffectiveTo ?? input.EffectiveFrom ?? DateOnly.FromDateTime(DateTime.UtcNow),
            PeriodTotalDays = 1,
            SegmentDays = 1,
            PreviousRate = preview.OriginalCalculatedAmount,
            RevisedRate = preview.FinalPayableAmount,
            PreviousEntitlement = preview.OriginalCalculatedAmount,
            RevisedEntitlement = preview.FinalPayableAmount,
            PreviouslyRecognisedAmount = preview.OriginalCalculatedAmount,
            SegmentAdjustmentAmount = preview.SignedManualAmount,
            PensionDelta = preview.EmployeePensionImpact,
            TaxDelta = 0m,
            FormulaDescription = preview.FormulaDescription,
            PolicyVersion = entity.PolicyVersion
        });

        entity.Approvals.Add(new PayrollAdjustmentApproval
        {
            OrganisationId = organisationId,
            ApprovalStep = 1,
            Action = input.SubmitImmediately ? "Submitted" : "Created",
            FromStatus = PayrollAdjustmentStatus.Draft,
            ToStatus = status,
            ActorUserId = actorUserId,
            Comment = input.ReasonText ?? input.Remarks ?? "Manual payroll adjustment created",
            ActionAtUtc = DateTime.UtcNow
        });

        db.PayrollAdjustments.Add(entity);

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = organisationId,
            UserId = actorUserId,
            ActionType = "CREATE_MANUAL_ADJUSTMENT",
            NewState = $"{code} {preview.SignedManualAmount:+0.00;-0.00;0.00} ({status})",
            Description = $"Manual adjustment created for Individual #{input.IndividualId}, Job #{input.JobId}: {input.Description}. Does not modify permanent remuneration.",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        _logger.LogInformation("Created manual adjustment {Id} ({Code}) for Org {Org}, Individual {Ind}",
            entity.PayrollAdjustmentId, entity.AdjustmentCode, organisationId, input.IndividualId);

        return PayrollAdjustmentService.MapToDto(entity, $"Staff #{entity.IndividualId}", $"EMP-{entity.IndividualId}", "General", "Employee");
    }
}
