using HRM.Core.DTOs.MultiIndustry;

namespace HRM.Application.Interfaces.MultiIndustry;

public interface IIndustryProfileService
{
    IReadOnlyList<IndustryProfileDescriptor> GetCatalog();
    OrganisationIndustryProfileDto GetOrganisationProfile(int organisationId);
    OrganisationIndustryProfileDto AssignProfile(int organisationId, OrganisationIndustryProfileDto profile, bool preserveExistingCapabilities = true);
    bool IsCapabilityEnabled(int organisationId, string capabilityKey);
    IndustryMigrationAssessmentDto AssessExistingOrganisation(int organisationId, bool isGovernmentEntity);
}

public interface ICompensationCalculationStrategy
{
    string CalculationMethodCode { get; }
    Task<CompensationCalculationResult> CalculateAsync(CompensationCalculationContext context, CancellationToken cancellationToken = default);
}

public interface ICompensationInputLedgerService
{
    Task<CompensationCalculationResult> CalculateAsync(CompensationCalculationContext context, CancellationToken cancellationToken = default);
    Task<ApprovedPayrollInputDto> RecordApprovedInputAsync(ApprovedPayrollInputDto input, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApprovedPayrollInputDto>> ConsumeInputsForPayrollRunAsync(int organisationId, int payrollRunId, CancellationToken cancellationToken = default);
    IReadOnlyList<ApprovedPayrollInputDto> ListInputs(int organisationId, bool unconsumedOnly = false);
}

public interface IExpatriateWorkforceService
{
    ExpatriateRecordDto SaveRecord(int organisationId, ExpatriateRecordDto record);
    IReadOnlyList<ExpatriateRecordDto> ListRecords(int organisationId);
    IReadOnlyList<ExpatriateRecordDto> GetExpiringPermits(int organisationId, int withinDays = 60);
}

public interface IHospitalityWorkforceService
{
    // Service Charge
    ServiceChargePeriodDto CreateServiceChargePeriod(int organisationId, ServiceChargePeriodDto period);
    Task<ServiceChargePeriodDto> CalculateAndApproveServiceChargeAsync(int organisationId, int periodId, IReadOnlyList<(int IndividualId, int JobId, decimal Units)> eligibleStaff, CancellationToken cancellationToken = default);
    IReadOnlyList<ServiceChargePeriodDto> ListServiceChargePeriods(int organisationId);

    // Staff Accommodation
    AccommodationRoomDto SaveRoom(int organisationId, AccommodationRoomDto room);
    AccommodationAssignmentDto AssignBed(int organisationId, int roomId, int individualId, int jobId);
    IReadOnlyList<AccommodationRoomDto> ListRooms(int organisationId);

    // Tourism Trips & Crew Certifications
    CrewCertificationDto SaveCrewCertification(int organisationId, CrewCertificationDto cert);
    TourismTripDto ScheduleTrip(int organisationId, TourismTripDto trip, string? requiredCertificateType = null);
    Task<IReadOnlyList<ApprovedPayrollInputDto>> CompleteTripAndEmitAllowancesAsync(int organisationId, int tripId, int jobIdFallback, CancellationToken cancellationToken = default);

    // Mobile / Field Attendance
    FieldAttendanceEventDto IngestFieldAttendance(int organisationId, FieldAttendanceEventDto evt);
    IReadOnlyList<FieldAttendanceEventDto> ListFieldAttendance(int organisationId);
}

public interface IAcademicWorkforceService
{
    AcademicWorkloadAssignmentDto RecordWorkload(int organisationId, AcademicWorkloadAssignmentDto assignment);
    Task<ApprovedPayrollInputDto> ApproveAndEmitRemunerationAsync(int organisationId, int assignmentId, CancellationToken cancellationToken = default);
    IReadOnlyList<AcademicWorkloadAssignmentDto> ListWorkloads(int organisationId);
}

public interface INgoAndRetailWorkforceService
{
    // NGO Multi-Source Funding
    IReadOnlyList<ProjectFundingAllocationDto> SetJobFundingAllocations(int organisationId, int jobId, IReadOnlyList<ProjectFundingAllocationDto> allocations);
    IReadOnlyList<ProjectFundingAllocationDto> GetJobFundingAllocations(int organisationId, int jobId);

    // Volunteers (strictly excluded from employee payroll)
    VolunteerRecordDto RegisterVolunteer(int organisationId, VolunteerRecordDto volunteer);
    IReadOnlyList<VolunteerRecordDto> ListVolunteers(int organisationId);

    // Sales Commissions
    Task<ApprovedPayrollInputDto?> RecordAndApproveCommissionAsync(int organisationId, SalesCommissionTransactionDto tx, CancellationToken cancellationToken = default);
}
