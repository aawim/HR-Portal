namespace HRM.Core.DTOs.EmploymentPolicies;

public enum OrganisationClassification
{
    GovernmentMinistry = 1,
    GovernmentAuthority = 2,
    GovernmentOffice = 3,
    IndependentInstitution = 4,
    StateOwnedEnterprise = 5,
    GovernmentOwnedCorporation = 6,
    PublicCorporation = 7,
    HoldingCompany = 8,
    Subsidiary = 9,
    PrivateLimitedCompany = 10,
    PublicLimitedCompany = 11,
    Partnership = 12,
    NonGovernmentalOrganisation = 13,
    EducationalInstitution = 14,
    HospitalityAndTourism = 15,
    OtherOrganisation = 16
}

public enum EmploymentRegimeType
{
    CivilService = 1,
    Corporate = 2,
    Executive = 3,
    Contractual = 4,
    Expatriate = 5,
    Temporary = 6,
    Apprenticeship = 7,
    Internship = 8,
    Seasonal = 9,
    Casual = 10,
    CollectiveAgreement = 11
}

public enum EmploymentPolicyType
{
    Compensation = 1,
    Payroll = 2,
    Attendance = 3,
    Leave = 4,
    Benefits = 5,
    Recruitment = 6,
    Performance = 7,
    CareerProgression = 8,
    Contracts = 9,
    Disciplinary = 10,
    Separation = 11,
    Governance = 12,
    Compliance = 13,
    Incentives = 14
}

public enum PolicyScopeLevel
{
    JurisdictionStatutory = 1,
    OrganisationFramework = 2,
    EmploymentRegime = 3,
    CollectiveAgreement = 4,
    BusinessUnitDivision = 5,
    EmployeeCategory = 6,
    JobPosition = 7,
    IndividualContract = 8,
    ApprovedException = 9
}

public enum PolicyStatus
{
    Draft = 1,
    PendingReview = 2,
    Approved = 3,
    Active = 4,
    Superseded = 5,
    Expired = 6,
    Rejected = 7
}

public enum SalaryProgressionMode
{
    FixedStep = 1,
    FlexibleBand = 2
}

public enum ContractLifecycleStatus
{
    Draft = 1,
    HrReview = 2,
    LegalReview = 3,
    ManagementApproval = 4,
    EmployeeAcceptance = 5,
    Active = 6,
    Amended = 7,
    Renewed = 8,
    Expired = 9,
    Terminated = 10
}

public enum GovernanceApprovalLevel
{
    LineManager = 1,
    DepartmentHead = 2,
    BusinessUnitDirector = 3,
    HrManager = 4,
    Chro = 5,
    FinanceManager = 6,
    Cfo = 7,
    Coo = 8,
    CeoOrManagingDirector = 9,
    ExecutiveCommittee = 10,
    RemunerationCommittee = 11,
    NominationCommittee = 12,
    BoardOfDirectors = 13
}

public sealed class EmploymentPolicyContext
{
    public int OrganisationId { get; set; }
    public int? LegalEntityId { get; set; }
    public int? IndividualId { get; set; }
    public int? JobId { get; set; }
    public EmploymentRegimeType? EmploymentRegime { get; set; }
    public int? ContractId { get; set; }
    public int? BusinessUnitId { get; set; }
    public string? EmployeeCategory { get; set; }
    public string JurisdictionCode { get; set; } = "MV";
    public EmploymentPolicyType PolicyType { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;
}

public sealed class JurisdictionComplianceRuleDto
{
    public int RuleId { get; set; }
    public string JurisdictionCode { get; set; } = "MV";
    public EmploymentPolicyType PolicyType { get; set; }
    public string RuleCode { get; set; } = "";
    public string ParameterKey { get; set; } = "";
    public string ConstraintOperator { get; set; } = "Min"; // Min | Max | Exact
    public decimal RequiredValue { get; set; }
    public string LegalSourceReference { get; set; } = "";
    public bool IsVerifiedRegulatorySource { get; set; }
    public bool IsMandatory { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = new(2020, 1, 1);
    public DateTime? EffectiveTo { get; set; }
}

public sealed class EmploymentPolicyDto
{
    public int PolicyId { get; set; }
    public int OrganisationId { get; set; }
    public int? LegalEntityId { get; set; }
    public string FrameworkCode { get; set; } = "DEFAULT";
    public string PolicyCode { get; set; } = "";
    public string PolicyName { get; set; } = "";
    public EmploymentPolicyType PolicyType { get; set; }
    public PolicyScopeLevel ScopeLevel { get; set; } = PolicyScopeLevel.OrganisationFramework;
    public EmploymentRegimeType? TargetRegime { get; set; }
    public int? TargetBusinessUnitId { get; set; }
    public string? TargetEmployeeCategory { get; set; }
    public int? TargetJobId { get; set; }
    public int? TargetContractId { get; set; }
    public int? TargetIndividualId { get; set; }
    public string JurisdictionCode { get; set; } = "MV";
    public int VersionNumber { get; set; } = 1;
    public PolicyStatus Status { get; set; } = PolicyStatus.Draft;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public Dictionary<string, string> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ResolvedEmploymentPolicyDto
{
    public int ResolvedPolicyId { get; set; }
    public string PolicyCode { get; set; } = "";
    public string PolicyName { get; set; } = "";
    public int PolicyVersion { get; set; }
    public DateTime EffectiveDate { get; set; }
    public PolicyScopeLevel PolicySource { get; set; }
    public List<string> ApplicableStatutoryConstraints { get; set; } = [];
    public List<string> AppliedExceptions { get; set; } = [];
    public string ConflictResolutionExplanation { get; set; } = "";
    public Dictionary<string, string> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class PolicyValidationResultDto
{
    public bool IsValid => Violations.Count == 0;
    public List<string> Violations { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

public sealed class PolicyTemplateDto
{
    public string TemplateCode { get; set; } = "";
    public string Name { get; set; } = "";
    public OrganisationClassification SuggestedClassification { get; set; }
    public string Description { get; set; } = "";
    public bool IsLegallyCertified { get; set; } = false; // Always editable starting point
    public List<EmploymentRegimeType> DefaultRegimes { get; set; } = [];
    public Dictionary<string, string> StarterParameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class CorporateSalaryBandDto
{
    public int SalaryBandId { get; set; }
    public int OrganisationId { get; set; }
    public string GradeCode { get; set; } = "";
    public string GradeName { get; set; } = "";
    public string JobFamily { get; set; } = "";
    public string GradeCategory { get; set; } = "Corporate"; // Executive | Management | Technical | Operational | Corporate
    public SalaryProgressionMode ProgressionMode { get; set; } = SalaryProgressionMode.FlexibleBand;
    public decimal MinimumSalary { get; set; }
    public decimal MidpointSalary { get; set; }
    public decimal MaximumSalary { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public bool BonusEligible { get; set; } = true;
    public bool OvertimeEligible { get; set; }
    public bool IncrementEligible { get; set; } = true;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
    public bool IsApproved { get; set; } = true;
}

public sealed class SalaryBandEvaluationResult
{
    public bool WithinBand { get; set; }
    public bool RequiresExceptionApproval { get; set; }
    public decimal CompaRatioPercent { get; set; }
    public string Message { get; set; } = "";
}

public sealed class EmploymentContractDto
{
    public int ContractId { get; set; }
    public int OrganisationId { get; set; }
    public int? LegalEntityId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string ContractNumber { get; set; } = "";
    public string ContractType { get; set; } = "Permanent"; // Permanent | FixedTerm | Executive | Probationary | PartTime | Seasonal | Expatriate
    public EmploymentRegimeType EmploymentRegime { get; set; } = EmploymentRegimeType.Corporate;
    public int VersionNumber { get; set; } = 1;
    public int? SupersedesContractId { get; set; }
    public ContractLifecycleStatus Status { get; set; } = ContractLifecycleStatus.Draft;
    public decimal BaseSalary { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EndDate { get; set; }
    public int ProbationDays { get; set; } = 90;
    public int NoticePeriodDays { get; set; } = 30;
    public bool EmployeeAccepted { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MeritIncrementProposalDto
{
    public int ProposalId { get; set; }
    public int OrganisationId { get; set; }
    public int JobId { get; set; }
    public int IndividualId { get; set; }
    public decimal CurrentSalary { get; set; }
    public decimal ProposedSalary { get; set; }
    public decimal PerformanceRating { get; set; }
    public bool PerformanceApproved { get; set; }
    public bool BudgetValidated { get; set; }
    public GovernanceApprovalLevel RequiredApprovalLevel { get; set; }
    public bool IsApproved { get; set; }
    public int? ApprovedByUserId { get; set; }
    public string Status { get; set; } = "Draft";
}

public sealed class IncentiveSchemeDto
{
    public int SchemeId { get; set; }
    public int OrganisationId { get; set; }
    public string SchemeCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string SchemeType { get; set; } = "PerformanceBonus"; // PerformanceBonus | ExecutiveIncentive | SalesCommission | ProfitSharing | AttendanceIncentive
    public string CalculationFormula { get; set; } = "BASIC * 0.10";
    public decimal? MaxCapAmount { get; set; }
    public decimal ManagementApprovalLimit { get; set; } = 50000m;
    public bool RequiresBoardApprovalAboveLimit { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class IncentiveAllocationDto
{
    public int AllocationId { get; set; }
    public int OrganisationId { get; set; }
    public int SchemeId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public decimal CalculatedAmount { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public GovernanceApprovalLevel RequiredApprovalLevel { get; set; }
    public string ApprovalStatus { get; set; } = "PendingApproval";
    public bool RequiresBoardApproval { get; set; }
    public int? ApprovedByUserId { get; set; }
}

public sealed class BenefitPlanDto
{
    public int BenefitPlanId { get; set; }
    public int OrganisationId { get; set; }
    public string PlanCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string BenefitType { get; set; } = "MedicalInsurance";
    public string ProviderName { get; set; } = "";
    public decimal CoverageLimit { get; set; }
    public decimal EmployerContribution { get; set; }
    public decimal EmployeeContribution { get; set; }
    public bool IncludesDependants { get; set; }
    public EmploymentRegimeType? EligibleRegime { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class WorkforceBudgetDto
{
    public int BudgetId { get; set; }
    public int OrganisationId { get; set; }
    public int FiscalYear { get; set; } = DateTime.UtcNow.Year;
    public int ApprovedHeadcount { get; set; }
    public int ActualHeadcount { get; set; }
    public decimal ApprovedPayrollBudget { get; set; }
    public decimal CommittedPayrollCost { get; set; }
    public decimal AvailableBudget => ApprovedPayrollBudget - CommittedPayrollCost;
    public string CurrencyCode { get; set; } = "MVR";
    public bool IsApproved { get; set; } = true;
}

public sealed class CorporateGroupDto
{
    public int GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public int HoldingOrganisationId { get; set; }
    public List<int> SubsidiaryOrganisationIds { get; set; } = [];
}

public sealed class GroupConsolidatedReportDto
{
    public int GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public int SubsidiaryCount { get; set; }
    public int TotalHeadcount { get; set; }
    public decimal ConsolidatedPayrollCommitment { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public bool ContainsIndividualSalaryDetails { get; set; } = false; // Strictly false for group-level rollups
}

public sealed class FinalSettlementComponentDto
{
    public string ComponentCode { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsDeduction { get; set; }
    public decimal Amount { get; set; }
    public bool IsApprovedLiability { get; set; } = true;
    public bool IsDisputed { get; set; }
}

public sealed class FinalSettlementCalculationDto
{
    public int SettlementId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string SeparationReason { get; set; } = "Resignation";
    public decimal TotalEarnings { get; set; }
    public decimal TotalApprovedDeductions { get; set; }
    public decimal NetSettlementAmount { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public bool HrApproved { get; set; }
    public bool FinanceApproved { get; set; }
    public string Status { get; set; } = "PendingHrApproval";
    public List<string> ExcludedDisputedItems { get; set; } = [];
    public List<FinalSettlementComponentDto> Components { get; set; } = [];
}

public sealed class BackdatedAdjustmentPreviewDto
{
    public int OriginalPayrollRunId { get; set; }
    public bool OriginalPayrollRemainsImmutable { get; set; } = true;
    public decimal OriginalAmount { get; set; }
    public decimal RecalculatedAmount { get; set; }
    public decimal RetroactiveAdjustmentDelta => RecalculatedAmount - OriginalAmount;
    public string CurrencyCode { get; set; } = "MVR";
    public string Explanation { get; set; } = "";
}

public sealed class OrganisationPolicyOverviewDto
{
    public int OrganisationId { get; set; }
    public OrganisationClassification Classification { get; set; } = OrganisationClassification.StateOwnedEnterprise;
    public int ActiveRegimesCount { get; set; }
    public int ActivePoliciesCount { get; set; }
    public int DraftPoliciesCount { get; set; }
    public int PendingApprovalsCount { get; set; }
    public int ComplianceWarningsCount { get; set; }
    public int ActiveSalaryBandsCount { get; set; }
    public int ActiveContractsCount { get; set; }
    public int ActiveIncentiveSchemesCount { get; set; }
}
