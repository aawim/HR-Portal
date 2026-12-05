using HRM.Core.DTOs.EmploymentPolicies;

namespace HRM.Application.Interfaces.EmploymentPolicies;

public interface IEmploymentPolicyResolver
{
    Task<ResolvedEmploymentPolicyDto> ResolveAsync(EmploymentPolicyContext context, CancellationToken cancellationToken = default);
}

public interface IStatutoryComplianceService
{
    Task<JurisdictionComplianceRuleDto> SaveRuleAsync(JurisdictionComplianceRuleDto rule, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JurisdictionComplianceRuleDto>> GetRulesAsync(string jurisdictionCode, EmploymentPolicyType? policyType = null, DateTime? effectiveDate = null, CancellationToken cancellationToken = default);
    Task<PolicyValidationResultDto> ValidateAgainstStatutoryRulesAsync(EmploymentPolicyDto policy, CancellationToken cancellationToken = default);
}

public interface IEmploymentPolicyValidationService
{
    Task<PolicyValidationResultDto> ValidatePolicyAsync(EmploymentPolicyDto policy, CancellationToken cancellationToken = default);
    bool ValidateSafeFormulaExpression(string formula, out string? errorMessage);
}

public interface IEmploymentPolicyService
{
    Task<EmploymentPolicyDto> CreateOrUpdateDraftAsync(int organisationId, EmploymentPolicyDto policy, int actorUserId, CancellationToken cancellationToken = default);
    Task<EmploymentPolicyDto> DuplicateFrameworkAsDraftAsync(int organisationId, int sourcePolicyId, string newPolicyCode, int actorUserId, CancellationToken cancellationToken = default);
    Task<EmploymentPolicyDto> ActivatePolicyAsync(int organisationId, int policyId, int actorUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmploymentPolicyDto>> ListPoliciesAsync(int organisationId, EmploymentPolicyType? policyType = null, CancellationToken cancellationToken = default);
    Task<OrganisationPolicyOverviewDto> GetOverviewAsync(int organisationId, CancellationToken cancellationToken = default);
    IReadOnlyList<PolicyTemplateDto> GetStarterTemplates();
}

public interface IEmploymentPolicySimulationService
{
    Task<ResolvedEmploymentPolicyDto> SimulateAsync(EmploymentPolicyContext context, EmploymentPolicyDto? candidateDraftPolicy = null, CancellationToken cancellationToken = default);
    BackdatedAdjustmentPreviewDto CalculateBackdatedRetroactiveDelta(int originalPayrollRunId, decimal originalAmount, decimal newPolicyAmount, string currencyCode);
}

public interface ICommercialEmploymentService
{
    // Corporate Salary Bands
    CorporateSalaryBandDto SaveSalaryBand(int organisationId, CorporateSalaryBandDto band);
    IReadOnlyList<CorporateSalaryBandDto> ListSalaryBands(int organisationId);
    SalaryBandEvaluationResult EvaluateSalaryAgainstBand(int organisationId, int salaryBandId, decimal proposedSalary);

    // Employment Contracts (immutable signed versions)
    EmploymentContractDto CreateContract(int organisationId, EmploymentContractDto contract);
    EmploymentContractDto AdvanceContractStatus(int organisationId, int contractId, ContractLifecycleStatus nextStatus);
    EmploymentContractDto RenewOrAmendContract(int organisationId, int existingContractId, decimal newBaseSalary, DateTime newStartDate, DateTime? newEndDate);
    IReadOnlyList<EmploymentContractDto> ListContracts(int organisationId);

    // Merit Increments & Incentives & Governance Routing
    WorkforceBudgetDto SaveBudget(int organisationId, WorkforceBudgetDto budget);
    WorkforceBudgetDto? GetBudget(int organisationId, int fiscalYear);
    MeritIncrementProposalDto ProposeMeritIncrement(int organisationId, MeritIncrementProposalDto proposal, decimal managementLimit = 10000m);
    MeritIncrementProposalDto ApproveMeritIncrement(int organisationId, int proposalId, int approverUserId);

    IncentiveSchemeDto SaveIncentiveScheme(int organisationId, IncentiveSchemeDto scheme);
    IReadOnlyList<IncentiveSchemeDto> ListIncentiveSchemes(int organisationId);
    IncentiveAllocationDto CalculateAndRouteIncentive(int organisationId, int schemeId, int individualId, int jobId, decimal amount, string currencyCode);
    IReadOnlyList<IncentiveAllocationDto> ListIncentiveAllocations(int organisationId);

    // Benefits
    BenefitPlanDto SaveBenefitPlan(int organisationId, BenefitPlanDto plan);
    IReadOnlyList<BenefitPlanDto> ListBenefitPlans(int organisationId);

    // Corporate Groups & Consolidated Reporting
    CorporateGroupDto CreateCorporateGroup(string groupName, int holdingOrgId, IEnumerable<int> subsidiaryOrgIds);
    GroupConsolidatedReportDto GetConsolidatedGroupReport(int groupId, int fiscalYear);

    // Final Settlement
    FinalSettlementCalculationDto CalculateFinalSettlement(int organisationId, int individualId, int jobId, string separationReason, string currencyCode, IEnumerable<FinalSettlementComponentDto> components);
    FinalSettlementCalculationDto ApproveFinalSettlement(int organisationId, int settlementId, bool isFinanceApproval);
}
