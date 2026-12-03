using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HRM.Application.Features.Payroll;
using HRM.Models;
using HRM.Models.Payroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRM.Services.Payroll;

public sealed class RemunerationRevisionService : IRemunerationRevisionService
{
    private readonly IDbContextFactory<HrmTeContext> _factory;
    private readonly IPayComponentPeriodResolver _periodResolver;
    private readonly IPayrollAdjustmentCalculator _calculator;
    private readonly ILogger<RemunerationRevisionService> _logger;

    public RemunerationRevisionService(
        IDbContextFactory<HrmTeContext> factory,
        IPayComponentPeriodResolver periodResolver,
        IPayrollAdjustmentCalculator calculator,
        ILogger<RemunerationRevisionService> logger)
    {
        _factory = factory;
        _periodResolver = periodResolver;
        _calculator = calculator;
        _logger = logger;
    }

    public async Task<RemunerationRevisionDto> RegisterRevisionAsync(
        int organisationId, RegisterRemunerationRevisionInput input, int actorUserId, CancellationToken ct = default)
    {
        if (input.Items.Count == 0)
            throw new InvalidOperationException("At least one remuneration revision component item is required.");

        await using var db = await _factory.CreateDbContextAsync(ct);

        string idempotencyKey = BuildRevisionIdempotencyKey(organisationId, input.IndividualId, input.JobId, input.SourceType, input.SourceReference, input.EffectiveDate);
        var existing = await db.RemunerationRevisions
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.IdempotencyKey == idempotencyKey, ct);

        if (existing != null)
        {
            return await MapRevisionAsync(db, existing, ct);
        }

        var revision = new RemunerationRevision
        {
            OrganisationId = organisationId,
            DivisionStructureId = input.DivisionStructureId,
            IndividualId = input.IndividualId,
            JobId = input.JobId,
            PreviousJobId = input.PreviousJobId,
            PreviousPositionId = input.PreviousPositionId,
            NewPositionId = input.NewPositionId,
            PreviousStepNumber = input.PreviousStepNumber,
            NewStepNumber = input.NewStepNumber,
            RevisionCode = $"REV-{input.EffectiveDate:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SourceType = input.SourceType,
            SourceReference = string.IsNullOrWhiteSpace(input.SourceReference) ? input.SourceType.ToString() : input.SourceReference.Trim(),
            SourceEntityId = input.SourceEntityId,
            EffectiveDate = input.EffectiveDate,
            IsApprovedSourceTransaction = input.IsApprovedSourceTransaction,
            Status = input.IsApprovedSourceTransaction ? RemunerationRevisionStatus.PendingEvaluation : RemunerationRevisionStatus.Detected,
            Summary = input.Summary,
            IdempotencyKey = idempotencyKey,
            CreatedByUserId = actorUserId,
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var item in input.Items)
        {
            string code = item.ComponentCode.Trim().ToUpperInvariant();
            revision.Items.Add(new RemunerationRevisionItem
            {
                ComponentCode = code,
                ComponentName = string.IsNullOrWhiteSpace(item.ComponentName) ? code : item.ComponentName.Trim(),
                ComponentType = item.ComponentType,
                RateType = item.RateType,
                PreviousRate = item.PreviousRate,
                NewRate = item.NewRate,
                RateDelta = item.NewRate - item.PreviousRate,
                WasEligible = item.WasEligible,
                IsEligible = item.IsEligible,
                IsPensionable = item.IsPensionable,
                IsTaxable = item.IsTaxable,
                EffectiveFrom = input.EffectiveDate,
                EffectiveTo = item.EffectiveTo
            });
        }

        db.RemunerationRevisions.Add(revision);

        // Enqueue transactional outbox event for reliable processing
        db.RemunerationChangeOutbox.Add(new RemunerationChangeOutbox
        {
            OrganisationId = organisationId,
            IndividualId = input.IndividualId,
            JobId = input.JobId,
            SourceType = input.SourceType,
            SourceReference = revision.SourceReference,
            EffectiveDate = input.EffectiveDate,
            PayloadJson = JsonSerializer.Serialize(new { revision.RevisionCode, input.IndividualId, input.JobId, input.EffectiveDate }),
            IdempotencyKey = $"OUTBOX:{idempotencyKey}",
            Status = input.IsApprovedSourceTransaction ? "Pending" : "Held",
            CreatedAtUtc = DateTime.UtcNow
        });

        db.PayrollAuditEvents.Add(new PayrollAuditEvent
        {
            OrganisationId = organisationId,
            UserId = actorUserId,
            ActionType = "REGISTER_REMUNERATION_REVISION",
            NewState = revision.Status.ToString(),
            Description = $"Registered revision {revision.RevisionCode} ({input.SourceType}) for Individual #{input.IndividualId} effective {input.EffectiveDate:yyyy-MM-dd}.",
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        return await MapRevisionAsync(db, revision, ct);
    }

    public async Task<List<RemunerationRevisionDto>> GetRevisionsAsync(
        int organisationId, int? individualId = null, RemunerationRevisionStatus? status = null, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var query = db.RemunerationRevisions
            .AsNoTracking()
            .Include(r => r.Items)
            .Where(r => r.OrganisationId == organisationId);

        if (individualId.HasValue)
            query = query.Where(r => r.IndividualId == individualId.Value);
        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var list = await query.OrderByDescending(r => r.EffectiveDate).ThenByDescending(r => r.RemunerationRevisionId).ToListAsync(ct);
        var result = new List<RemunerationRevisionDto>(list.Count);
        foreach (var r in list)
            result.Add(await MapRevisionAsync(db, r, ct));
        return result;
    }

    public async Task<List<PayrollAdjustmentDto>> EvaluateRevisionAndGenerateAdjustmentsAsync(
        int organisationId, int revisionId, int targetPayrollPeriodId, int actorUserId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        var revision = await db.RemunerationRevisions
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.RemunerationRevisionId == revisionId, ct)
            ?? throw new InvalidOperationException("Remuneration revision not found in this organisation.");

        if (!revision.IsApprovedSourceTransaction)
            throw new InvalidOperationException("Only approved and effective HR transactions can generate payable payroll adjustments.");

        var targetPeriod = await db.PayrollPeriods
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OrganisationId == organisationId && p.PayrollPeriodId == targetPayrollPeriodId, ct)
            ?? throw new InvalidOperationException("Target payroll period not found.");

        if (targetPeriod.PeriodStatus is PayrollPeriodStatus.Locked or PayrollPeriodStatus.Closed or PayrollPeriodStatus.Archived)
            throw new InvalidOperationException($"Target payroll period ({targetPeriod.PeriodYear}-{targetPeriod.PeriodMonth:D2}) is locked or closed.");

        var periodPolicies = await db.PayComponentPeriodPolicies
            .AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.IsActive)
            .ToListAsync(ct);

        var componentPolicies = await db.PayComponentPolicies
            .AsNoTracking()
            .Where(p => p.OrganisationId == organisationId && p.IsActive)
            .ToListAsync(ct);

        // If the revision effective date falls in an earlier (already locked/closed) month than the target payment period,
        // calculate the adjustment against the revision's original affected month while posting it to targetPayrollPeriodId.
        int calcYear = revision.EffectiveDate.Year;
        int calcMonth = revision.EffectiveDate.Month;
        bool isPriorMonthRevision = calcYear < targetPeriod.PeriodYear ||
                                    (calcYear == targetPeriod.PeriodYear && calcMonth < targetPeriod.PeriodMonth);

        int resolvedCalcYear = isPriorMonthRevision ? calcYear : targetPeriod.PeriodYear;
        int resolvedCalcMonth = isPriorMonthRevision ? calcMonth : targetPeriod.PeriodMonth;

        var originalPeriod = isPriorMonthRevision
            ? await db.PayrollPeriods.AsNoTracking()
                .FirstOrDefaultAsync(p => p.OrganisationId == organisationId &&
                                          p.PeriodYear == resolvedCalcYear &&
                                          p.PeriodMonth == resolvedCalcMonth, ct)
            : targetPeriod;

        var statutoryPolicy = await PayrollStatutoryPolicyLoader.LoadAsync(db, organisationId, targetPeriod.PeriodEndDate, ct);
        var generatedAdjustments = new List<PayrollAdjustment>();

        foreach (var item in revision.Items)
        {
            var periodPolicy = periodPolicies
                .Where(p => p.ComponentCode.Equals(item.ComponentCode, StringComparison.OrdinalIgnoreCase) &&
                            p.EffectiveFrom <= targetPeriod.PeriodEndDate &&
                            (!p.EffectiveTo.HasValue || p.EffectiveTo.Value >= targetPeriod.PeriodStartDate))
                .OrderByDescending(p => p.EffectiveFrom)
                .FirstOrDefault();

            var compPolicy = componentPolicies
                .Where(p => p.ComponentCode.Equals(item.ComponentCode, StringComparison.OrdinalIgnoreCase) &&
                            p.EffectiveFrom <= targetPeriod.PeriodEndDate &&
                            (!p.EffectiveTo.HasValue || p.EffectiveTo.Value >= targetPeriod.PeriodStartDate))
                .OrderByDescending(p => p.EffectiveFrom)
                .FirstOrDefault();

            var resolvedPeriod = _periodResolver.ResolvePeriod(
                item.ComponentCode,
                resolvedCalcYear,
                resolvedCalcMonth,
                periodPolicy);

            var strategy = compPolicy?.DefaultSalaryStrategy ?? SalaryAdjustmentStrategy.NewSalaryPlusOldDifference;
            var calcMethod = compPolicy?.DefaultCalculationMethod
                ?? (item.RateType == RemunerationRateType.PerEligibleAttendedDay
                    ? AdjustmentCalculationMethod.ActualAttendanceBased
                    : AdjustmentCalculationMethod.CalendarDayProration);

            var historicalSegments = new List<RemunerationSegmentInput>
            {
                new(
                    EffectiveFrom: resolvedPeriod.CalculationStartDate,
                    EffectiveTo: resolvedPeriod.CalculationEndDate,
                    Rate: item.PreviousRate,
                    RateType: item.RateType,
                    IsEligible: item.WasEligible,
                    IsPensionable: item.IsPensionable,
                    IsTaxable: item.IsTaxable,
                    SourceReference: "Previous Entitlement")
            };

            var revisedSegments = new List<RemunerationSegmentInput>();
            if (item.EffectiveFrom > resolvedPeriod.CalculationStartDate)
            {
                revisedSegments.Add(new RemunerationSegmentInput(
                    EffectiveFrom: resolvedPeriod.CalculationStartDate,
                    EffectiveTo: item.EffectiveFrom.AddDays(-1),
                    Rate: item.PreviousRate,
                    RateType: item.RateType,
                    IsEligible: item.WasEligible,
                    IsPensionable: item.IsPensionable,
                    IsTaxable: item.IsTaxable,
                    SourceReference: "Prior Segment"));
            }
            revisedSegments.Add(new RemunerationSegmentInput(
                EffectiveFrom: item.EffectiveFrom < resolvedPeriod.CalculationStartDate ? resolvedPeriod.CalculationStartDate : item.EffectiveFrom,
                EffectiveTo: item.EffectiveTo ?? resolvedPeriod.CalculationEndDate,
                Rate: item.NewRate,
                RateType: item.RateType,
                IsEligible: item.IsEligible,
                IsPensionable: item.IsPensionable,
                IsTaxable: item.IsTaxable,
                SourceReference: revision.SourceReference));

            // Determine existing non-duplicated non-draft adjustments for this revision/component/period
            decimal existingApprovedOrApplied = await db.PayrollAdjustments
                .AsNoTracking()
                .Where(a => a.OrganisationId == organisationId &&
                            a.IndividualId == revision.IndividualId &&
                            a.JobId == revision.JobId &&
                            a.ComponentCode == item.ComponentCode &&
                            a.TargetPayrollPeriodId == targetPayrollPeriodId &&
                            a.Status != PayrollAdjustmentStatus.Draft &&
                            a.Status != PayrollAdjustmentStatus.Cancelled &&
                            a.Status != PayrollAdjustmentStatus.Rejected &&
                            a.Status != PayrollAdjustmentStatus.Reversed)
                .SumAsync(a => a.IsAddition ? a.Amount : -a.Amount, ct);

            // For allowances (non-basic), use DirectSegmented / RetroactiveArrearsRecovery unless configured otherwise
            bool isBasic = item.ComponentType == SalaryComponentType.BasicSalary ||
                           item.ComponentCode.Equals("BASIC", StringComparison.OrdinalIgnoreCase);

            var effectiveStrategy = isBasic ? strategy : SalaryAdjustmentStrategy.RetroactiveArrearsRecovery;

            var calcRequest = new ComponentAdjustmentCalculationRequest(
                ComponentCode: item.ComponentCode,
                ComponentName: item.ComponentName,
                ComponentType: item.ComponentType,
                Period: resolvedPeriod,
                Strategy: effectiveStrategy,
                CalculationMethod: calcMethod,
                HistoricalSegments: historicalSegments,
                RevisedSegments: revisedSegments,
                PreviouslyRecognisedAmount: 0m,
                ExistingNonDuplicatedAdjustments: existingApprovedOrApplied,
                BasePaymentAmount: isBasic && effectiveStrategy == SalaryAdjustmentStrategy.NewSalaryPlusOldDifference ? item.NewRate : 0m,
                EmployeePensionRate: statutoryPolicy.EmployeePensionRate,
                EmployerPensionRate: statutoryPolicy.EmployerPensionRate,
                PensionEligible: true,
                IsPensionable: compPolicy?.IsPensionable ?? item.IsPensionable,
                IsTaxable: compPolicy?.IsTaxable ?? item.IsTaxable,
                RoundingMode: compPolicy?.RoundingMode ?? FinancialRoundingMode.AwayFromZero,
                RoundingPrecision: compPolicy?.RoundingPrecision ?? 2,
                PolicyVersion: compPolicy?.PolicyVersion ?? resolvedPeriod.PolicyVersion
            );

            var calcResult = _calculator.CalculateComponentAdjustment(calcRequest);
            if (calcResult.OutstandingAdjustmentAmount == 0m) continue;

            string adjIdempotencyKey = $"ADJ:REV:{revision.RemunerationRevisionId}:{item.ComponentCode}:{targetPayrollPeriodId}";

            // Replace draft recalculation rather than creating duplicate financial obligations
            var existingDraft = await db.PayrollAdjustments
                .Include(a => a.Details)
                .FirstOrDefaultAsync(a => a.OrganisationId == organisationId && a.IdempotencyKey == adjIdempotencyKey, ct);

            if (existingDraft != null && existingDraft.Status != PayrollAdjustmentStatus.Draft)
            {
                // Already submitted/approved/finalised — never duplicate or overwrite
                continue;
            }

            decimal absAmount = Math.Abs(calcResult.OutstandingAdjustmentAmount);
            bool isAddition = calcResult.OutstandingAdjustmentAmount >= 0m;
            decimal majorThreshold = compPolicy?.MajorAdjustmentThreshold ?? 5000m;
            decimal minorThreshold = compPolicy?.MinorAdjustmentThreshold ?? 500m;
            var riskLevel = absAmount >= majorThreshold * 2m ? AdjustmentRiskLevel.Critical
                : absAmount >= majorThreshold ? AdjustmentRiskLevel.Major
                : absAmount >= minorThreshold ? AdjustmentRiskLevel.Minor
                : AdjustmentRiskLevel.Low;

            PayrollAdjustment adj;
            if (existingDraft != null)
            {
                adj = existingDraft;
                db.PayrollAdjustmentDetails.RemoveRange(adj.Details);
                adj.Details.Clear();
            }
            else
            {
                adj = new PayrollAdjustment
                {
                    OrganisationId = organisationId,
                    DivisionStructureId = revision.DivisionStructureId,
                    JobId = revision.JobId,
                    IndividualId = revision.IndividualId,
                    AdjustmentCode = $"ADJ-{targetPeriod.PeriodYear}{targetPeriod.PeriodMonth:D2}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                    ComponentCode = item.ComponentCode,
                    OriginType = AdjustmentOriginType.AutomaticRevision,
                    Status = PayrollAdjustmentStatus.Draft,
                    IdempotencyKey = adjIdempotencyKey,
                    RemunerationRevisionId = revision.RemunerationRevisionId,
                    CreatedByUserId = actorUserId,
                    CreatedAtUtc = DateTime.UtcNow
                };
                db.PayrollAdjustments.Add(adj);
            }

            adj.Description = $"{item.ComponentName} Adjustment ({revision.SourceType})";
            adj.Direction = isAddition ? AdjustmentDirection.Addition : AdjustmentDirection.DeductionRecovery;
            adj.IsAddition = isAddition;
            adj.Amount = absAmount;
            adj.OriginalCalculatedAmount = calcResult.OutstandingAdjustmentAmount;
            adj.ManualAdjustmentAmount = 0m;
            adj.FinalPayableAmount = calcResult.OutstandingAdjustmentAmount;
            adj.CalculationMethod = calcResult.CalculationMethod;
            adj.Strategy = calcResult.Strategy;
            adj.OriginalPayrollPeriodId = originalPeriod?.PayrollPeriodId ?? targetPayrollPeriodId;
            adj.TargetPayrollPeriodId = targetPayrollPeriodId;
            adj.EffectiveFrom = item.EffectiveFrom;
            adj.EffectiveTo = item.EffectiveTo ?? resolvedPeriod.CalculationEndDate;
            adj.Rate = item.NewRate;
            adj.Quantity = 1m;
            adj.IsTaxable = compPolicy?.IsTaxable ?? item.IsTaxable;
            adj.IsPensionable = compPolicy?.IsPensionable ?? item.IsPensionable;
            adj.ReasonText = $"Automatic salary revision: {revision.SourceReference}";
            adj.RiskLevel = riskLevel;
            adj.PolicyVersion = calcResult.PolicyVersion;
            adj.UpdatedAtUtc = DateTime.UtcNow;

            foreach (var seg in calcResult.Segments)
            {
                adj.Details.Add(new PayrollAdjustmentDetail
                {
                    SegmentOrder = seg.SegmentOrder,
                    SegmentStart = seg.SegmentStart,
                    SegmentEnd = seg.SegmentEnd,
                    PeriodTotalDays = seg.PeriodTotalDays,
                    SegmentDays = seg.SegmentDays,
                    EligibleAttendedDays = seg.EligibleAttendedDays,
                    PreviousRate = seg.PreviousRate,
                    RevisedRate = seg.RevisedRate,
                    PreviousEntitlement = seg.PreviousEntitlement,
                    RevisedEntitlement = seg.RevisedEntitlement,
                    PreviouslyRecognisedAmount = seg.PreviouslyRecognisedAmount,
                    SegmentAdjustmentAmount = seg.SegmentAdjustmentAmount,
                    PensionDelta = seg.PensionDelta,
                    TaxDelta = seg.TaxDelta,
                    FormulaDescription = seg.FormulaDescription,
                    PolicyVersion = calcResult.PolicyVersion
                });
            }

            // Record immutable calculation snapshot
            var inputsJson = JsonSerializer.Serialize(calcRequest);
            var outputsJson = JsonSerializer.Serialize(calcResult);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputsJson + outputsJson)));
            db.PayrollCalculationSnapshots.Add(new PayrollCalculationSnapshot
            {
                OrganisationId = organisationId,
                PayrollPeriodId = targetPayrollPeriodId,
                IndividualId = revision.IndividualId,
                JobId = revision.JobId,
                SnapshotType = "AutomaticRevisionAdjustment",
                PolicyVersion = calcResult.PolicyVersion,
                ContentHash = hash,
                InputsJson = inputsJson,
                OutputsJson = outputsJson,
                CreatedByUserId = actorUserId,
                CreatedAtUtc = DateTime.UtcNow
            });

            generatedAdjustments.Add(adj);
        }

        revision.Status = generatedAdjustments.Count > 0
            ? RemunerationRevisionStatus.AdjustmentsGenerated
            : RemunerationRevisionStatus.Evaluated;
        revision.EvaluatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        _logger.LogInformation("Evaluated revision {RevId} and generated {Count} draft adjustment(s)",
            revisionId, generatedAdjustments.Count);

        return generatedAdjustments.Select(a => PayrollAdjustmentService.MapToDto(a, $"Staff #{a.IndividualId}", $"EMP-{a.IndividualId}", "General", "Employee")).ToList();
    }

    public async Task<int> ProcessPendingOutboxEventsAsync(int organisationId, int targetPayrollPeriodId, int actorUserId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var pending = await db.RemunerationChangeOutbox
            .Where(o => o.OrganisationId == organisationId && o.Status == "Pending")
            .OrderBy(o => o.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);

        int processed = 0;
        foreach (var evt in pending)
        {
            evt.Status = "Processing";
            evt.AttemptCount++;
            await db.SaveChangesAsync(ct);

            try
            {
                var revKey = evt.IdempotencyKey.StartsWith("OUTBOX:", StringComparison.Ordinal)
                    ? evt.IdempotencyKey["OUTBOX:".Length..]
                    : evt.IdempotencyKey;

                var revision = await db.RemunerationRevisions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.IdempotencyKey == revKey, ct);

                if (revision != null && revision.IsApprovedSourceTransaction)
                {
                    await EvaluateRevisionAndGenerateAdjustmentsAsync(organisationId, revision.RemunerationRevisionId, targetPayrollPeriodId, actorUserId, ct);
                }

                evt.Status = "Processed";
                evt.ProcessedAtUtc = DateTime.UtcNow;
                processed++;
            }
            catch (Exception ex)
            {
                evt.Status = "Failed";
                evt.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            }
            await db.SaveChangesAsync(ct);
        }

        return processed;
    }

    private static string BuildRevisionIdempotencyKey(
        int organisationId, int individualId, int jobId, RemunerationRevisionSourceType sourceType, string sourceRef, DateOnly effectiveDate)
    {
        return $"REV:{organisationId}:{individualId}:{jobId}:{(int)sourceType}:{sourceRef.Trim().ToUpperInvariant()}:{effectiveDate:yyyyMMdd}";
    }

    private static async Task<RemunerationRevisionDto> MapRevisionAsync(HrmTeContext db, RemunerationRevision r, CancellationToken ct)
    {
        var name = await db.Individuals.AsNoTracking()
            .Where(i => i.BusinessEntityId == r.IndividualId)
            .Select(i => (i.FirstNameEnglish + " " + i.LastNameEnglish).Trim())
            .FirstOrDefaultAsync(ct) ?? $"Staff #{r.IndividualId}";

        return new RemunerationRevisionDto(
            r.RemunerationRevisionId,
            r.OrganisationId,
            r.IndividualId,
            name,
            r.JobId,
            r.PreviousJobId,
            r.PreviousPositionId,
            r.NewPositionId,
            r.PreviousStepNumber,
            r.NewStepNumber,
            r.RevisionCode,
            r.SourceType,
            r.SourceReference,
            r.EffectiveDate,
            r.IsApprovedSourceTransaction,
            r.Status,
            r.Summary,
            r.CreatedAtUtc,
            r.Items.Select(i => new RemunerationRevisionItemDto(
                i.RemunerationRevisionItemId,
                i.ComponentCode,
                i.ComponentName,
                i.ComponentType,
                i.RateType,
                i.PreviousRate,
                i.NewRate,
                i.RateDelta,
                i.WasEligible,
                i.IsEligible,
                i.IsPensionable,
                i.IsTaxable,
                i.EffectiveFrom,
                i.EffectiveTo
            )).ToList()
        );
    }
}
