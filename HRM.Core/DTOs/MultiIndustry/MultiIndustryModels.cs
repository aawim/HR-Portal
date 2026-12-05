namespace HRM.Core.DTOs.MultiIndustry;

public static class IndustryProfileCodes
{
    public const string Government = "GOVERNMENT";
    public const string IndependentAuthority = "INDEPENDENT_AUTHORITY";
    public const string LocalCouncil = "LOCAL_COUNCIL";
    public const string Soe = "SOE";
    public const string Corporate = "CORPORATE";
    public const string Hospitality = "HOSPITALITY";
    public const string Resort = "RESORT";
    public const string Hotel = "HOTEL";
    public const string Guesthouse = "GUESTHOUSE";
    public const string Tourism = "TOURISM";
    public const string Marine = "MARINE";
    public const string Education = "EDUCATION";
    public const string University = "UNIVERSITY";
    public const string School = "SCHOOL";
    public const string Preschool = "PRESCHOOL";
    public const string Ngo = "NGO";
    public const string Retail = "RETAIL";
    public const string Sme = "SME";
    public const string Custom = "CUSTOM";
}

public static class PlatformCapabilityKeys
{
    public const string CoreEmployees = "core.employees";
    public const string CoreOrganisations = "core.organisations";
    public const string CorePositions = "core.positions";
    public const string TimeAttendance = "time.attendance";
    public const string TimeWorkPlanning = "time.work-planning";
    public const string TimeFieldAttendance = "time.field-attendance";
    public const string PayrollProcessing = "payroll.processing";
    public const string PayrollHourlyCompensation = "payroll.hourly-compensation";
    public const string PayrollSessionCompensation = "payroll.session-compensation";
    public const string PayrollCommissions = "payroll.commissions";
    public const string ComplianceManagement = "compliance.management";
    public const string HospitalityServiceCharge = "hospitality.service-charge";
    public const string HospitalityAccommodation = "hospitality.accommodation";
    public const string HospitalityTransport = "hospitality.transport";
    public const string HospitalityMeals = "hospitality.meals";
    public const string TourismTripAssignments = "tourism.trip-assignments";
    public const string MarineCrewManagement = "marine.crew-management";
    public const string EducationAcademicWorkload = "education.academic-workload";
    public const string EducationLecturerRemuneration = "education.lecturer-remuneration";
    public const string EducationSubstituteTeaching = "education.substitute-teaching";
    public const string NgoFundingAllocations = "ngo.funding-allocations";
    public const string NgoVolunteers = "ngo.volunteers";
    public const string CorporateGroupManagement = "corporate.group-management";
    public const string CorporateBenefits = "corporate.benefits";
    public const string RetailBranchWorkforce = "retail.branch-workforce";
    public const string SimplifiedWorkspace = "ui.simplified-workspace";
    public const string IntegrationsSap = "integrations.sap";
    public const string IntegrationsBanking = "integrations.banking";
}

public static class RemunerationMethodCodes
{
    public const string MonthlySalary = "MONTHLY_SALARY";
    public const string DailyWage = "DAILY_WAGE";
    public const string HourlyWage = "HOURLY_WAGE";
    public const string SessionRate = "SESSION_RATE";
    public const string ShiftRate = "SHIFT_RATE";
    public const string TripRate = "TRIP_RATE";
    public const string TaskRate = "TASK_RATE";
    public const string PieceRate = "PIECE_RATE";
    public const string Commission = "COMMISSION";
    public const string ServiceCharge = "SERVICE_CHARGE";
    public const string PerformanceBonus = "PERFORMANCE_BONUS";
    public const string ProjectPayment = "PROJECT_PAYMENT";
    public const string ContractPayment = "CONTRACT_PAYMENT";
    public const string FixedAllowance = "FIXED_ALLOWANCE";
    public const string VariableAllowance = "VARIABLE_ALLOWANCE";
    public const string Reimbursement = "REIMBURSEMENT";
    public const string HybridCompensation = "HYBRID_COMPENSATION";
}

public enum ConfigurationComplexityLevel
{
    Essential = 1,
    Standard = 2,
    Advanced = 3,
    Enterprise = 4,
    Custom = 5
}

public sealed record IndustryProfileDescriptor(
    string ProfileCode,
    string ProfileName,
    string Description,
    string? ParentProfileCode,
    IReadOnlyList<string> RecommendedCapabilities,
    IReadOnlyList<string> OptionalCapabilities,
    bool SimplifiedWorkspaceDefault = false);

public sealed class OrganisationIndustryProfileDto
{
    public int OrganisationId { get; set; }
    public string PrimaryProfileCode { get; set; } = IndustryProfileCodes.Government;
    public List<string> SecondaryProfileCodes { get; set; } = [];
    public string OwnershipType { get; set; } = "Public"; // Public | StateOwnedEnterprise | Private | NonProfit | JointVenture
    public string LegalEntityType { get; set; } = "GovernmentEntity";
    public string OperationalActivity { get; set; } = "Administration";
    public string OrganisationSize { get; set; } = "Enterprise"; // Micro | Small | Medium | Large | Enterprise
    public string JurisdictionCode { get; set; } = "MV";
    public ConfigurationComplexityLevel ComplexityLevel { get; set; } = ConfigurationComplexityLevel.Standard;
    public HashSet<string> EnabledCapabilities { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool SimplifiedNavigationEnabled { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class IndustryMigrationAssessmentDto
{
    public int OrganisationId { get; set; }
    public string RecommendedProfileCode { get; set; } = "";
    public bool PreservesExistingPolicies { get; set; } = true;
    public List<string> RecommendedCapabilitiesToEnable { get; set; } = [];
    public List<string> Notes { get; set; } = [];
}

// -----------------------------------------------------------------------------
// Stage 2: Universal Compensation Strategies, Approved Input Ledger & Expatriates
// -----------------------------------------------------------------------------
public sealed class CompensationCalculationContext
{
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string CalculationMethodCode { get; set; } = RemunerationMethodCodes.MonthlySalary;
    public decimal Quantity { get; set; } = 1m;
    public decimal Rate { get; set; }
    public decimal? CapAmount { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public int RoundingPrecision { get; set; } = 2;
}

public sealed class CompensationCalculationResult
{
    public string CalculationMethodCode { get; set; } = "";
    public decimal GrossAmount { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public string CalculationBreakdown { get; set; } = "";
}

public sealed class ApprovedPayrollInputDto
{
    public long InputId { get; set; }
    public int OrganisationId { get; set; }
    public string SourceModule { get; set; } = ""; // Attendance | ServiceCharge | TourismTrip | AcademicWorkload | SalesCommission | Manual
    public string SourceRecordId { get; set; } = "";
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string ComponentCode { get; set; } = "";
    public string CalculationMethodCode { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public DateTime EarningPeriodStart { get; set; }
    public DateTime EarningPeriodEnd { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public bool IsApproved { get; set; } = true;
    public bool IsConsumedByPayroll { get; set; }
    public int? ConsumedPayrollRunId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ExpatriateRecordDto
{
    public int ExpatriateRecordId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string Nationality { get; set; } = "";
    public string PassportNumber { get; set; } = "";
    public DateTime PassportExpiryDate { get; set; }
    public string WorkPermitReference { get; set; } = "";
    public DateTime WorkPermitExpiryDate { get; set; }
    public string? VisaReference { get; set; }
    public DateTime? VisaExpiryDate { get; set; }
    public string SponsoringOrganisation { get; set; } = "";
    public bool MedicalFitnessVerified { get; set; }
    public bool InsuranceActive { get; set; }
}

// -----------------------------------------------------------------------------
// Stage 3: Hospitality, Tourism, Marine & Field Attendance
// -----------------------------------------------------------------------------
public sealed class ServiceChargePeriodDto
{
    public int PeriodId { get; set; }
    public int OrganisationId { get; set; }
    public string OperationalLocation { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public decimal TotalCollectedAmount { get; set; }
    public decimal EligibleDistributionAmount { get; set; }
    public string ApprovalStatus { get; set; } = "Draft"; // Draft | Approved | Distributed
    public bool IsConsumedByPayroll { get; set; }
    public List<ServiceChargeDistributionItemDto> DistributionItems { get; set; } = [];
}

public sealed class ServiceChargeDistributionItemDto
{
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public decimal EligibleUnits { get; set; }
    public decimal CalculatedAmount { get; set; }
    public string? PayrollInputIdempotencyKey { get; set; }
}

public sealed class AccommodationRoomDto
{
    public int RoomId { get; set; }
    public int OrganisationId { get; set; }
    public string BuildingName { get; set; } = "";
    public string RoomNumber { get; set; } = "";
    public int BedCapacity { get; set; } = 1;
    public int OccupiedBeds { get; set; }
    public bool UnderMaintenance { get; set; }
    public int AvailableBeds => UnderMaintenance ? 0 : Math.Max(0, BedCapacity - OccupiedBeds);
}

public sealed class AccommodationAssignmentDto
{
    public int AssignmentId { get; set; }
    public int OrganisationId { get; set; }
    public int RoomId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public DateTime CheckInDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? CheckOutDate { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class CrewCertificationDto
{
    public int CertificationId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public string CertificateType { get; set; } = ""; // CaptainLicense | DiveInstructor | SafetyOfficer
    public string IssuingAuthority { get; set; } = "";
    public string CertificateNumber { get; set; } = "";
    public DateTime IssueDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public bool IsVerified { get; set; }
}

public sealed class TourismTripDto
{
    public int TripId { get; set; }
    public int OrganisationId { get; set; }
    public string TripType { get; set; } = "Diving"; // Diving | Snorkelling | Fishing | AirportTransfer | Excursion
    public string VesselReference { get; set; } = "";
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string Status { get; set; } = "Scheduled"; // Scheduled | InProgress | Completed | Cancelled
    public decimal TripAllowanceRate { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public List<int> AssignedCrewIndividualIds { get; set; } = [];
}

public sealed class FieldAttendanceEventDto
{
    public string EventId { get; set; } = Guid.NewGuid().ToString("N");
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string DeviceId { get; set; } = "";
    public string EventType { get; set; } = "CheckIn"; // CheckIn | CheckOut
    public DateTime DeviceTimestampUtc { get; set; } = DateTime.UtcNow;
    public DateTime ServerReceiptUtc { get; set; } = DateTime.UtcNow;
    public bool GeofenceVerified { get; set; }
    public bool CapturedOffline { get; set; }
    public string? TripOrAssignmentReference { get; set; }
    public bool IsDuplicateIgnored { get; set; }
}

// -----------------------------------------------------------------------------
// Stage 4: Education & Academic Workforce
// -----------------------------------------------------------------------------
public sealed class AcademicWorkloadAssignmentDto
{
    public int AssignmentId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string CampusCode { get; set; } = "";
    public string AcademicPeriod { get; set; } = "";
    public string ModuleCode { get; set; } = "";
    public string WorkloadCategory { get; set; } = "Lecture"; // Lecture | Practical | ExamSupervision | Marking | Research
    public decimal ApprovedUnits { get; set; }
    public decimal RatePerUnit { get; set; }
    public string CurrencyCode { get; set; } = "MVR";
    public decimal TotalAmount => Math.Round(ApprovedUnits * RatePerUnit, 2, MidpointRounding.AwayFromZero);
    public bool IsVerifiedBySupervisor { get; set; }
    public bool IsApprovedByAdmin { get; set; }
    public string? PayrollInputIdempotencyKey { get; set; }
}

// -----------------------------------------------------------------------------
// Stage 5: NGO Project Funding, Volunteers & Sales Commissions
// -----------------------------------------------------------------------------
public sealed class ProjectFundingAllocationDto
{
    public int AllocationId { get; set; }
    public int OrganisationId { get; set; }
    public int JobId { get; set; }
    public string DonorOrGrantCode { get; set; } = "";
    public string ProjectCode { get; set; } = "";
    public decimal AllocationPercentage { get; set; }
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EffectiveTo { get; set; }
}

public sealed class VolunteerRecordDto
{
    public int VolunteerId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public string ProgrammeName { get; set; } = "";
    public decimal LoggedHours { get; set; }
    public decimal ApprovedReimbursementAmount { get; set; }
    public bool IsExcludedFromEmployeePayroll { get; set; } = true;
}

public sealed class SalesCommissionTransactionDto
{
    public int CommissionId { get; set; }
    public int OrganisationId { get; set; }
    public int IndividualId { get; set; }
    public int JobId { get; set; }
    public string ExternalSaleReference { get; set; } = "";
    public decimal SaleAmount { get; set; }
    public decimal CommissionRatePercent { get; set; }
    public decimal CommissionAmount => Math.Round(SaleAmount * (CommissionRatePercent / 100m), 2, MidpointRounding.AwayFromZero);
    public string CurrencyCode { get; set; } = "MVR";
    public bool IsCancelledOrRefunded { get; set; }
    public bool IsApproved { get; set; }
}
