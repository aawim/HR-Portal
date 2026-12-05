using System.Collections.Concurrent;
using HRM.Application.Interfaces.MultiIndustry;
using HRM.Core.DTOs.MultiIndustry;

namespace HRM.Application.Services.MultiIndustry;

public sealed class StandardUnitRateStrategy(string methodCode) : ICompensationCalculationStrategy
{
    public string CalculationMethodCode { get; } = methodCode;

    public Task<CompensationCalculationResult> CalculateAsync(CompensationCalculationContext context, CancellationToken cancellationToken = default)
    {
        var raw = context.Quantity * context.Rate;
        if (context.CapAmount.HasValue && raw > context.CapAmount.Value)
            raw = context.CapAmount.Value;

        var precision = Math.Clamp(context.RoundingPrecision, 0, 4);
        var rounded = Math.Round(raw, precision, MidpointRounding.AwayFromZero);

        return Task.FromResult(new CompensationCalculationResult
        {
            CalculationMethodCode = CalculationMethodCode,
            GrossAmount = rounded,
            CurrencyCode = context.CurrencyCode,
            CalculationBreakdown = $"{CalculationMethodCode}: {context.Quantity:0.##} x {context.Rate:N2} = {context.CurrencyCode} {rounded:N2}"
        });
    }
}

/// <summary>
/// Universal compensation strategy dispatcher and idempotent Approved Payroll Input Ledger.
/// Prevents paying the same approved attendance, session, trip, service charge, or commission input twice.
/// </summary>
public sealed class CompensationInputLedgerService : ICompensationInputLedgerService, IExpatriateWorkforceService
{
    private readonly Dictionary<string, ICompensationCalculationStrategy> _strategies;
    private readonly ConcurrentDictionary<long, ApprovedPayrollInputDto> _inputs = new();
    private readonly ConcurrentDictionary<string, long> _idempotencyIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, ExpatriateRecordDto> _expatriates = new();
    private long _nextInputId = 1;
    private int _nextExpatId = 1;

    public CompensationInputLedgerService()
    {
        var list = new ICompensationCalculationStrategy[]
        {
            new StandardUnitRateStrategy(RemunerationMethodCodes.MonthlySalary),
            new StandardUnitRateStrategy(RemunerationMethodCodes.DailyWage),
            new StandardUnitRateStrategy(RemunerationMethodCodes.HourlyWage),
            new StandardUnitRateStrategy(RemunerationMethodCodes.SessionRate),
            new StandardUnitRateStrategy(RemunerationMethodCodes.ShiftRate),
            new StandardUnitRateStrategy(RemunerationMethodCodes.TripRate),
            new StandardUnitRateStrategy(RemunerationMethodCodes.TaskRate),
            new StandardUnitRateStrategy(RemunerationMethodCodes.Commission),
            new StandardUnitRateStrategy(RemunerationMethodCodes.ServiceCharge),
            new StandardUnitRateStrategy(RemunerationMethodCodes.ContractPayment)
        };
        _strategies = list.ToDictionary(s => s.CalculationMethodCode, StringComparer.OrdinalIgnoreCase);
    }

    public Task<CompensationCalculationResult> CalculateAsync(CompensationCalculationContext context, CancellationToken cancellationToken = default)
    {
        if (!_strategies.TryGetValue(context.CalculationMethodCode, out var strategy))
            throw new InvalidOperationException($"Unsupported compensation calculation method '{context.CalculationMethodCode}'.");

        return strategy.CalculateAsync(context, cancellationToken);
    }

    public Task<ApprovedPayrollInputDto> RecordApprovedInputAsync(ApprovedPayrollInputDto input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.OrganisationId <= 0) throw new ArgumentOutOfRangeException(nameof(input));
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey))
            input.IdempotencyKey = $"{input.OrganisationId}:{input.SourceModule}:{input.SourceRecordId}:{input.JobId}:{input.ComponentCode}";

        var scopedKey = $"{input.OrganisationId}|{input.IdempotencyKey}";
        if (_idempotencyIndex.TryGetValue(scopedKey, out var existingId) && _inputs.TryGetValue(existingId, out var existing))
        {
            // Idempotent: never create a duplicate payable input.
            return Task.FromResult(existing);
        }

        input.InputId = Interlocked.Increment(ref _nextInputId);
        input.Amount = Math.Round(input.Amount, 2, MidpointRounding.AwayFromZero);
        input.CreatedAtUtc = DateTime.UtcNow;

        _inputs[input.InputId] = input;
        _idempotencyIndex[scopedKey] = input.InputId;
        return Task.FromResult(input);
    }

    public Task<IReadOnlyList<ApprovedPayrollInputDto>> ConsumeInputsForPayrollRunAsync(int organisationId, int payrollRunId, CancellationToken cancellationToken = default)
    {
        var consumed = new List<ApprovedPayrollInputDto>();
        foreach (var item in _inputs.Values.Where(i => i.OrganisationId == organisationId && i.IsApproved && !i.IsConsumedByPayroll))
        {
            item.IsConsumedByPayroll = true;
            item.ConsumedPayrollRunId = payrollRunId;
            consumed.Add(item);
        }
        return Task.FromResult<IReadOnlyList<ApprovedPayrollInputDto>>(consumed);
    }

    public IReadOnlyList<ApprovedPayrollInputDto> ListInputs(int organisationId, bool unconsumedOnly = false)
        => _inputs.Values
            .Where(i => i.OrganisationId == organisationId && (!unconsumedOnly || !i.IsConsumedByPayroll))
            .OrderByDescending(i => i.CreatedAtUtc)
            .ToList();

    // -------------------------------------------------------------------------
    // Expatriate Workforce Management
    // -------------------------------------------------------------------------
    public ExpatriateRecordDto SaveRecord(int organisationId, ExpatriateRecordDto record)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        if (record.ExpatriateRecordId > 0 && _expatriates.TryGetValue(record.ExpatriateRecordId, out var existing) && existing.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Cannot modify an expatriate record belonging to another organisation.");

        record.OrganisationId = organisationId;
        if (record.ExpatriateRecordId <= 0) record.ExpatriateRecordId = Interlocked.Increment(ref _nextExpatId);
        _expatriates[record.ExpatriateRecordId] = record;
        return record;
    }

    public IReadOnlyList<ExpatriateRecordDto> ListRecords(int organisationId)
        => _expatriates.Values.Where(e => e.OrganisationId == organisationId).OrderBy(e => e.WorkPermitExpiryDate).ToList();

    public IReadOnlyList<ExpatriateRecordDto> GetExpiringPermits(int organisationId, int withinDays = 60)
    {
        var cutoff = DateTime.UtcNow.Date.AddDays(withinDays);
        return _expatriates.Values
            .Where(e => e.OrganisationId == organisationId &&
                (e.WorkPermitExpiryDate.Date <= cutoff || e.PassportExpiryDate.Date <= cutoff || (e.VisaExpiryDate.HasValue && e.VisaExpiryDate.Value.Date <= cutoff)))
            .OrderBy(e => e.WorkPermitExpiryDate)
            .ToList();
    }
}
