using System.Collections.Concurrent;
using HRM.Application.Interfaces.EmploymentPolicies;
using HRM.Core.DTOs.EmploymentPolicies;

namespace HRM.Application.Services.EmploymentPolicies;

/// <summary>
/// Implements enterprise SOE & commercial HR capabilities: corporate salary bands,
/// immutable versioned employment contracts, budget-validated merit increments,
/// Board/Committee-routed incentives, benefits, corporate groups, and final settlements.
/// </summary>
public sealed class CommercialEmploymentService : ICommercialEmploymentService
{
    private readonly IEmploymentPolicyValidationService _validator;

    private readonly ConcurrentDictionary<int, CorporateSalaryBandDto> _salaryBands = new();
    private readonly ConcurrentDictionary<int, EmploymentContractDto> _contracts = new();
    private readonly ConcurrentDictionary<(int OrgId, int FiscalYear), WorkforceBudgetDto> _budgets = new();
    private readonly ConcurrentDictionary<int, MeritIncrementProposalDto> _increments = new();
    private readonly ConcurrentDictionary<int, IncentiveSchemeDto> _schemes = new();
    private readonly ConcurrentDictionary<int, IncentiveAllocationDto> _allocations = new();
    private readonly ConcurrentDictionary<int, BenefitPlanDto> _benefits = new();
    private readonly ConcurrentDictionary<int, CorporateGroupDto> _groups = new();
    private readonly ConcurrentDictionary<int, FinalSettlementCalculationDto> _settlements = new();

    private int _nextBandId = 1;
    private int _nextContractId = 1;
    private int _nextBudgetId = 1;
    private int _nextIncrementId = 1;
    private int _nextSchemeId = 1;
    private int _nextAllocationId = 1;
    private int _nextBenefitId = 1;
    private int _nextGroupId = 1;
    private int _nextSettlementId = 1;

    public CommercialEmploymentService(IEmploymentPolicyValidationService validator)
    {
        _validator = validator;
    }

    // -------------------------------------------------------------------------
    // Corporate Salary Bands
    // -------------------------------------------------------------------------
    public CorporateSalaryBandDto SaveSalaryBand(int organisationId, CorporateSalaryBandDto band)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        if (band.MinimumSalary < 0 || band.MaximumSalary < band.MinimumSalary)
            throw new ArgumentException("Salary band MaximumSalary must be >= MinimumSalary.");

        if (band.SalaryBandId > 0 && _salaryBands.TryGetValue(band.SalaryBandId, out var existing) && existing.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Cannot modify a salary band belonging to another organisation.");

        band.OrganisationId = organisationId;
        if (band.SalaryBandId <= 0) band.SalaryBandId = Interlocked.Increment(ref _nextBandId);
        if (band.MidpointSalary <= 0) band.MidpointSalary = Math.Round((band.MinimumSalary + band.MaximumSalary) / 2m, 2);
        _salaryBands[band.SalaryBandId] = band;
        return band;
    }

    public IReadOnlyList<CorporateSalaryBandDto> ListSalaryBands(int organisationId)
        => _salaryBands.Values.Where(b => b.OrganisationId == organisationId).OrderBy(b => b.GradeCode).ToList();

    public SalaryBandEvaluationResult EvaluateSalaryAgainstBand(int organisationId, int salaryBandId, decimal proposedSalary)
    {
        if (!_salaryBands.TryGetValue(salaryBandId, out var band) || band.OrganisationId != organisationId)
            throw new KeyNotFoundException("Salary band not found for this organisation.");

        var within = proposedSalary >= band.MinimumSalary && proposedSalary <= band.MaximumSalary;
        var compa = band.MidpointSalary > 0 ? Math.Round(proposedSalary / band.MidpointSalary * 100m, 2) : 100m;

        return new SalaryBandEvaluationResult
        {
            WithinBand = within,
            RequiresExceptionApproval = !within,
            CompaRatioPercent = compa,
            Message = within
                ? $"Proposed salary {band.CurrencyCode} {proposedSalary:N2} is within approved band {band.GradeCode} ({band.MinimumSalary:N2}–{band.MaximumSalary:N2})."
                : $"Proposed salary {band.CurrencyCode} {proposedSalary:N2} is outside band {band.GradeCode} ({band.MinimumSalary:N2}–{band.MaximumSalary:N2}); exception approval workflow required."
        };
    }

    // -------------------------------------------------------------------------
    // Employment Contracts (Immutable Signed Versions)
    // -------------------------------------------------------------------------
    public EmploymentContractDto CreateContract(int organisationId, EmploymentContractDto contract)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        contract.OrganisationId = organisationId;
        contract.ContractId = Interlocked.Increment(ref _nextContractId);
        if (string.IsNullOrWhiteSpace(contract.ContractNumber))
            contract.ContractNumber = $"CTR-{organisationId}-{DateTime.UtcNow:yyyy}-{contract.ContractId:D4}";
        contract.Status = ContractLifecycleStatus.Draft;
        contract.VersionNumber = 1;
        _contracts[contract.ContractId] = contract;
        return contract;
    }

    public EmploymentContractDto AdvanceContractStatus(int organisationId, int contractId, ContractLifecycleStatus nextStatus)
    {
        if (!_contracts.TryGetValue(contractId, out var contract) || contract.OrganisationId != organisationId)
            throw new KeyNotFoundException("Employment contract not found for this organisation.");

        contract.Status = nextStatus;
        if (nextStatus == ContractLifecycleStatus.Active)
        {
            contract.EmployeeAccepted = true;
            contract.AcceptedAtUtc ??= DateTime.UtcNow;
        }
        return contract;
    }

    public EmploymentContractDto RenewOrAmendContract(
        int organisationId,
        int existingContractId,
        decimal newBaseSalary,
        DateTime newStartDate,
        DateTime? newEndDate)
    {
        if (!_contracts.TryGetValue(existingContractId, out var original) || original.OrganisationId != organisationId)
            throw new KeyNotFoundException("Original employment contract not found for this organisation.");

        // Preserve original contract immutably; create a new versioned contract record.
        var renewed = new EmploymentContractDto
        {
            ContractId = Interlocked.Increment(ref _nextContractId),
            OrganisationId = organisationId,
            LegalEntityId = original.LegalEntityId,
            IndividualId = original.IndividualId,
            JobId = original.JobId,
            ContractNumber = original.ContractNumber,
            ContractType = original.ContractType,
            EmploymentRegime = original.EmploymentRegime,
            VersionNumber = original.VersionNumber + 1,
            SupersedesContractId = original.ContractId,
            Status = ContractLifecycleStatus.ManagementApproval,
            BaseSalary = newBaseSalary,
            CurrencyCode = original.CurrencyCode,
            StartDate = newStartDate.Date,
            EndDate = newEndDate?.Date,
            ProbationDays = 0,
            NoticePeriodDays = original.NoticePeriodDays
        };

        _contracts[renewed.ContractId] = renewed;
        return renewed;
    }

    public IReadOnlyList<EmploymentContractDto> ListContracts(int organisationId)
        => _contracts.Values.Where(c => c.OrganisationId == organisationId).OrderByDescending(c => c.CreatedAtUtc).ToList();

    // -------------------------------------------------------------------------
    // Workforce Budgets & Merit Increments
    // -------------------------------------------------------------------------
    public WorkforceBudgetDto SaveBudget(int organisationId, WorkforceBudgetDto budget)
    {
        budget.OrganisationId = organisationId;
        if (budget.BudgetId <= 0) budget.BudgetId = Interlocked.Increment(ref _nextBudgetId);
        _budgets[(organisationId, budget.FiscalYear)] = budget;
        return budget;
    }

    public WorkforceBudgetDto? GetBudget(int organisationId, int fiscalYear)
        => _budgets.TryGetValue((organisationId, fiscalYear), out var b) ? b : null;

    public MeritIncrementProposalDto ProposeMeritIncrement(
        int organisationId,
        MeritIncrementProposalDto proposal,
        decimal managementLimit = 10000m)
    {
        if (!proposal.PerformanceApproved)
            throw new InvalidOperationException("Performance score must be approved before proposing a merit increment.");

        var annualDelta = Math.Max(0m, (proposal.ProposedSalary - proposal.CurrentSalary) * 12m);
        var budget = GetBudget(organisationId, DateTime.UtcNow.Year);
        var withinBudget = budget is null || budget.AvailableBudget >= annualDelta;

        proposal.ProposalId = Interlocked.Increment(ref _nextIncrementId);
        proposal.OrganisationId = organisationId;
        proposal.BudgetValidated = withinBudget;
        proposal.RequiredApprovalLevel = annualDelta > managementLimit || !withinBudget
            ? GovernanceApprovalLevel.RemunerationCommittee
            : GovernanceApprovalLevel.CeoOrManagingDirector;
        proposal.Status = withinBudget ? "PendingManagementApproval" : "PendingBudgetExceptionApproval";
        _increments[proposal.ProposalId] = proposal;
        return proposal;
    }

    public MeritIncrementProposalDto ApproveMeritIncrement(int organisationId, int proposalId, int approverUserId)
    {
        if (!_increments.TryGetValue(proposalId, out var prop) || prop.OrganisationId != organisationId)
            throw new KeyNotFoundException("Merit increment proposal not found for this organisation.");

        if (!prop.BudgetValidated)
            throw new InvalidOperationException("Increment exceeds approved workforce budget; an authorised budget exception is required.");

        prop.IsApproved = true;
        prop.ApprovedByUserId = approverUserId;
        prop.Status = "Approved";
        return prop;
    }

    // -------------------------------------------------------------------------
    // Incentives & Board Governance Routing
    // -------------------------------------------------------------------------
    public IncentiveSchemeDto SaveIncentiveScheme(int organisationId, IncentiveSchemeDto scheme)
    {
        if (!_validator.ValidateSafeFormulaExpression(scheme.CalculationFormula, out var err))
            throw new InvalidOperationException($"Invalid incentive formula: {err}");

        scheme.OrganisationId = organisationId;
        if (scheme.SchemeId <= 0) scheme.SchemeId = Interlocked.Increment(ref _nextSchemeId);
        _schemes[scheme.SchemeId] = scheme;
        return scheme;
    }

    public IReadOnlyList<IncentiveSchemeDto> ListIncentiveSchemes(int organisationId)
        => _schemes.Values.Where(s => s.OrganisationId == organisationId).OrderBy(s => s.Name).ToList();

    public IncentiveAllocationDto CalculateAndRouteIncentive(
        int organisationId,
        int schemeId,
        int individualId,
        int jobId,
        decimal amount,
        string currencyCode)
    {
        if (!_schemes.TryGetValue(schemeId, out var scheme) || scheme.OrganisationId != organisationId)
            throw new KeyNotFoundException("Incentive scheme not found for this organisation.");

        var capped = scheme.MaxCapAmount.HasValue ? Math.Min(amount, scheme.MaxCapAmount.Value) : amount;
        var rounded = Math.Round(capped, 2, MidpointRounding.AwayFromZero);
        var exceedsManagement = rounded > scheme.ManagementApprovalLimit && scheme.RequiresBoardApprovalAboveLimit;

        var allocation = new IncentiveAllocationDto
        {
            AllocationId = Interlocked.Increment(ref _nextAllocationId),
            OrganisationId = organisationId,
            SchemeId = schemeId,
            IndividualId = individualId,
            JobId = jobId,
            CalculatedAmount = rounded,
            CurrencyCode = currencyCode,
            RequiresBoardApproval = exceedsManagement,
            RequiredApprovalLevel = exceedsManagement ? GovernanceApprovalLevel.BoardOfDirectors : GovernanceApprovalLevel.CeoOrManagingDirector,
            ApprovalStatus = exceedsManagement ? "PendingBoardApproval" : "PendingManagementApproval"
        };

        _allocations[allocation.AllocationId] = allocation;
        return allocation;
    }

    public IReadOnlyList<IncentiveAllocationDto> ListIncentiveAllocations(int organisationId)
        => _allocations.Values.Where(a => a.OrganisationId == organisationId).OrderByDescending(a => a.AllocationId).ToList();

    // -------------------------------------------------------------------------
    // Benefits Administration
    // -------------------------------------------------------------------------
    public BenefitPlanDto SaveBenefitPlan(int organisationId, BenefitPlanDto plan)
    {
        plan.OrganisationId = organisationId;
        if (plan.BenefitPlanId <= 0) plan.BenefitPlanId = Interlocked.Increment(ref _nextBenefitId);
        _benefits[plan.BenefitPlanId] = plan;
        return plan;
    }

    public IReadOnlyList<BenefitPlanDto> ListBenefitPlans(int organisationId)
        => _benefits.Values.Where(b => b.OrganisationId == organisationId).OrderBy(b => b.Name).ToList();

    // -------------------------------------------------------------------------
    // Corporate Groups & Consolidated Reporting (No Unauthorized Salary Leakage)
    // -------------------------------------------------------------------------
    public CorporateGroupDto CreateCorporateGroup(string groupName, int holdingOrgId, IEnumerable<int> subsidiaryOrgIds)
    {
        var group = new CorporateGroupDto
        {
            GroupId = Interlocked.Increment(ref _nextGroupId),
            GroupName = groupName.Trim(),
            HoldingOrganisationId = holdingOrgId,
            SubsidiaryOrganisationIds = subsidiaryOrgIds.Distinct().ToList()
        };
        _groups[group.GroupId] = group;
        return group;
    }

    public GroupConsolidatedReportDto GetConsolidatedGroupReport(int groupId, int fiscalYear)
    {
        if (!_groups.TryGetValue(groupId, out var group))
            throw new KeyNotFoundException("Corporate group not found.");

        var allOrgIds = new HashSet<int>(group.SubsidiaryOrganisationIds) { group.HoldingOrganisationId };
        int totalHeadcount = 0;
        decimal totalPayroll = 0m;

        foreach (var orgId in allOrgIds)
        {
            if (_budgets.TryGetValue((orgId, fiscalYear), out var b))
            {
                totalHeadcount += b.ActualHeadcount;
                totalPayroll += b.CommittedPayrollCost;
            }
        }

        return new GroupConsolidatedReportDto
        {
            GroupId = group.GroupId,
            GroupName = group.GroupName,
            SubsidiaryCount = group.SubsidiaryOrganisationIds.Count,
            TotalHeadcount = totalHeadcount,
            ConsolidatedPayrollCommitment = Math.Round(totalPayroll, 2),
            CurrencyCode = "MVR",
            ContainsIndividualSalaryDetails = false
        };
    }

    // -------------------------------------------------------------------------
    // Separation & Final Settlement (Never Deducts Disputed/Unapproved Liabilities)
    // -------------------------------------------------------------------------
    public FinalSettlementCalculationDto CalculateFinalSettlement(
        int organisationId,
        int individualId,
        int jobId,
        string separationReason,
        string currencyCode,
        IEnumerable<FinalSettlementComponentDto> components)
    {
        var list = components.ToList();
        var excluded = new List<string>();
        decimal earnings = 0m;
        decimal deductions = 0m;

        foreach (var c in list)
        {
            var amt = Math.Round(c.Amount, 2, MidpointRounding.AwayFromZero);
            if (!c.IsDeduction)
            {
                earnings += amt;
            }
            else if (c.IsDisputed || !c.IsApprovedLiability)
            {
                excluded.Add($"{c.ComponentCode}: excluded ({(c.IsDisputed ? "disputed" : "unapproved")} liability)");
            }
            else
            {
                deductions += amt;
            }
        }

        var settlement = new FinalSettlementCalculationDto
        {
            SettlementId = Interlocked.Increment(ref _nextSettlementId),
            OrganisationId = organisationId,
            IndividualId = individualId,
            JobId = jobId,
            SeparationReason = separationReason,
            TotalEarnings = earnings,
            TotalApprovedDeductions = deductions,
            NetSettlementAmount = earnings - deductions,
            CurrencyCode = currencyCode,
            Status = "PendingHrApproval",
            ExcludedDisputedItems = excluded,
            Components = list
        };

        _settlements[settlement.SettlementId] = settlement;
        return settlement;
    }

    public FinalSettlementCalculationDto ApproveFinalSettlement(int organisationId, int settlementId, bool isFinanceApproval)
    {
        if (!_settlements.TryGetValue(settlementId, out var s) || s.OrganisationId != organisationId)
            throw new KeyNotFoundException("Final settlement record not found for this organisation.");

        if (!isFinanceApproval)
        {
            s.HrApproved = true;
            s.Status = s.FinanceApproved ? "ApprovedForPayroll" : "PendingFinanceApproval";
        }
        else
        {
            if (!s.HrApproved)
                throw new InvalidOperationException("HR approval is required before Finance approval of final settlement.");
            s.FinanceApproved = true;
            s.Status = "ApprovedForPayroll";
        }

        return s;
    }
}
