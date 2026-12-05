using System.Collections.Concurrent;
using HRM.Application.Interfaces.MultiIndustry;
using HRM.Core.DTOs.MultiIndustry;

namespace HRM.Application.Services.MultiIndustry;

/// <summary>
/// Implements industry-specific extensions (Hospitality, Tourism, Marine, Field Attendance,
/// Education Academic Workload, NGO Funding & Volunteers, and Sales Commissions) on top of
/// existing employee, job, and payroll input ledger primitives without duplicating core engines.
/// </summary>
public sealed class IndustryExtensionsService :
    IHospitalityWorkforceService,
    IAcademicWorkforceService,
    INgoAndRetailWorkforceService
{
    private readonly ICompensationInputLedgerService _ledger;

    private readonly ConcurrentDictionary<int, ServiceChargePeriodDto> _serviceCharges = new();
    private readonly ConcurrentDictionary<int, AccommodationRoomDto> _rooms = new();
    private readonly ConcurrentDictionary<int, AccommodationAssignmentDto> _roomAssignments = new();
    private readonly ConcurrentDictionary<int, CrewCertificationDto> _crewCerts = new();
    private readonly ConcurrentDictionary<int, TourismTripDto> _trips = new();
    private readonly ConcurrentDictionary<string, FieldAttendanceEventDto> _fieldEvents = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<int, AcademicWorkloadAssignmentDto> _academicWorkloads = new();
    private readonly ConcurrentDictionary<(int OrgId, int JobId), IReadOnlyList<ProjectFundingAllocationDto>> _fundingAllocations = new();
    private readonly ConcurrentDictionary<int, VolunteerRecordDto> _volunteers = new();

    private int _nextScId = 1;
    private int _nextRoomId = 1;
    private int _nextRoomAssignId = 1;
    private int _nextCertId = 1;
    private int _nextTripId = 1;
    private int _nextAcademicId = 1;
    private int _nextVolunteerId = 1;

    public IndustryExtensionsService(ICompensationInputLedgerService ledger)
    {
        _ledger = ledger;
    }

    // -------------------------------------------------------------------------
    // Stage 3: Hospitality — Service Charge, Accommodation, Trips & Field Attendance
    // -------------------------------------------------------------------------
    public ServiceChargePeriodDto CreateServiceChargePeriod(int organisationId, ServiceChargePeriodDto period)
    {
        period.OrganisationId = organisationId;
        period.PeriodId = Interlocked.Increment(ref _nextScId);
        period.ApprovalStatus = "Draft";
        _serviceCharges[period.PeriodId] = period;
        return period;
    }

    public async Task<ServiceChargePeriodDto> CalculateAndApproveServiceChargeAsync(
        int organisationId,
        int periodId,
        IReadOnlyList<(int IndividualId, int JobId, decimal Units)> eligibleStaff,
        CancellationToken cancellationToken = default)
    {
        if (!_serviceCharges.TryGetValue(periodId, out var period) || period.OrganisationId != organisationId)
            throw new KeyNotFoundException("Service charge period not found for this organisation.");

        if (period.ApprovalStatus == "Distributed")
            throw new InvalidOperationException("Service charge period has already been approved and distributed; use an approved adjustment.");

        if (period.EligibleDistributionAmount <= 0m || eligibleStaff.Count == 0)
            throw new InvalidOperationException("Eligible distribution amount and at least one eligible employee are required.");

        var totalUnits = eligibleStaff.Sum(s => s.Units);
        if (totalUnits <= 0m) throw new InvalidOperationException("Total eligible units must be positive.");

        period.DistributionItems.Clear();
        foreach (var (indId, jobId, units) in eligibleStaff)
        {
            var share = Math.Round(period.EligibleDistributionAmount * (units / totalUnits), 2, MidpointRounding.AwayFromZero);
            var idempKey = $"SC:{organisationId}:{periodId}:{jobId}";

            await _ledger.RecordApprovedInputAsync(new ApprovedPayrollInputDto
            {
                OrganisationId = organisationId,
                SourceModule = "ServiceCharge",
                SourceRecordId = periodId.ToString(),
                IndividualId = indId,
                JobId = jobId,
                ComponentCode = "SERVICE_CHARGE",
                CalculationMethodCode = RemunerationMethodCodes.ServiceCharge,
                Quantity = units,
                Rate = Math.Round(period.EligibleDistributionAmount / totalUnits, 4),
                Amount = share,
                CurrencyCode = period.CurrencyCode,
                EarningPeriodStart = period.PeriodStart,
                EarningPeriodEnd = period.PeriodEnd,
                IdempotencyKey = idempKey,
                IsApproved = true
            }, cancellationToken);

            period.DistributionItems.Add(new ServiceChargeDistributionItemDto
            {
                IndividualId = indId,
                JobId = jobId,
                EligibleUnits = units,
                CalculatedAmount = share,
                PayrollInputIdempotencyKey = idempKey
            });
        }

        period.ApprovalStatus = "Distributed";
        return period;
    }

    public IReadOnlyList<ServiceChargePeriodDto> ListServiceChargePeriods(int organisationId)
        => _serviceCharges.Values.Where(s => s.OrganisationId == organisationId).OrderByDescending(s => s.PeriodStart).ToList();

    public AccommodationRoomDto SaveRoom(int organisationId, AccommodationRoomDto room)
    {
        room.OrganisationId = organisationId;
        if (room.RoomId <= 0) room.RoomId = Interlocked.Increment(ref _nextRoomId);
        _rooms[room.RoomId] = room;
        return room;
    }

    public AccommodationAssignmentDto AssignBed(int organisationId, int roomId, int individualId, int jobId)
    {
        if (!_rooms.TryGetValue(roomId, out var room) || room.OrganisationId != organisationId)
            throw new KeyNotFoundException("Accommodation room not found for this organisation.");

        if (room.UnderMaintenance || room.AvailableBeds <= 0)
            throw new InvalidOperationException($"Room {room.BuildingName}-{room.RoomNumber} has no available beds (capacity {room.BedCapacity}, occupied {room.OccupiedBeds}).");

        room.OccupiedBeds++;
        var assign = new AccommodationAssignmentDto
        {
            AssignmentId = Interlocked.Increment(ref _nextRoomAssignId),
            OrganisationId = organisationId,
            RoomId = roomId,
            IndividualId = individualId,
            JobId = jobId,
            CheckInDate = DateTime.UtcNow.Date,
            IsActive = true
        };
        _roomAssignments[assign.AssignmentId] = assign;
        return assign;
    }

    public IReadOnlyList<AccommodationRoomDto> ListRooms(int organisationId)
        => _rooms.Values.Where(r => r.OrganisationId == organisationId).OrderBy(r => r.BuildingName).ThenBy(r => r.RoomNumber).ToList();

    public CrewCertificationDto SaveCrewCertification(int organisationId, CrewCertificationDto cert)
    {
        cert.OrganisationId = organisationId;
        if (cert.CertificationId <= 0) cert.CertificationId = Interlocked.Increment(ref _nextCertId);
        _crewCerts[cert.CertificationId] = cert;
        return cert;
    }

    public TourismTripDto ScheduleTrip(int organisationId, TourismTripDto trip, string? requiredCertificateType = null)
    {
        if (!string.IsNullOrWhiteSpace(requiredCertificateType))
        {
            foreach (var indId in trip.AssignedCrewIndividualIds)
            {
                var hasValidCert = _crewCerts.Values.Any(c =>
                    c.OrganisationId == organisationId &&
                    c.IndividualId == indId &&
                    c.CertificateType.Equals(requiredCertificateType, StringComparison.OrdinalIgnoreCase) &&
                    c.IsVerified &&
                    c.ExpiryDate.Date >= trip.ScheduledStartUtc.Date);

                if (!hasValidCert)
                {
                    throw new InvalidOperationException($"Crew member Individual #{indId} lacks a valid, verified '{requiredCertificateType}' certification for trip date {trip.ScheduledStartUtc:yyyy-MM-dd}.");
                }
            }
        }

        trip.OrganisationId = organisationId;
        trip.TripId = Interlocked.Increment(ref _nextTripId);
        _trips[trip.TripId] = trip;
        return trip;
    }

    public async Task<IReadOnlyList<ApprovedPayrollInputDto>> CompleteTripAndEmitAllowancesAsync(
        int organisationId,
        int tripId,
        int jobIdFallback,
        CancellationToken cancellationToken = default)
    {
        if (!_trips.TryGetValue(tripId, out var trip) || trip.OrganisationId != organisationId)
            throw new KeyNotFoundException("Tourism trip not found for this organisation.");

        trip.Status = "Completed";
        var results = new List<ApprovedPayrollInputDto>();
        foreach (var indId in trip.AssignedCrewIndividualIds)
        {
            var input = await _ledger.RecordApprovedInputAsync(new ApprovedPayrollInputDto
            {
                OrganisationId = organisationId,
                SourceModule = "TourismTrip",
                SourceRecordId = tripId.ToString(),
                IndividualId = indId,
                JobId = jobIdFallback,
                ComponentCode = "TRIP_ALLOWANCE",
                CalculationMethodCode = RemunerationMethodCodes.TripRate,
                Quantity = 1m,
                Rate = trip.TripAllowanceRate,
                Amount = trip.TripAllowanceRate,
                CurrencyCode = trip.CurrencyCode,
                EarningPeriodStart = trip.ScheduledStartUtc.Date,
                EarningPeriodEnd = trip.ScheduledEndUtc.Date,
                IdempotencyKey = $"TRIP:{organisationId}:{tripId}:{indId}",
                IsApproved = true
            }, cancellationToken);
            results.Add(input);
        }
        return results;
    }

    public FieldAttendanceEventDto IngestFieldAttendance(int organisationId, FieldAttendanceEventDto evt)
    {
        var key = $"{organisationId}:{evt.EventId}";
        if (_fieldEvents.TryGetValue(key, out var existing))
        {
            return new FieldAttendanceEventDto
            {
                EventId = existing.EventId,
                OrganisationId = existing.OrganisationId,
                IndividualId = existing.IndividualId,
                JobId = existing.JobId,
                DeviceId = existing.DeviceId,
                EventType = existing.EventType,
                DeviceTimestampUtc = existing.DeviceTimestampUtc,
                ServerReceiptUtc = existing.ServerReceiptUtc,
                GeofenceVerified = existing.GeofenceVerified,
                CapturedOffline = existing.CapturedOffline,
                TripOrAssignmentReference = existing.TripOrAssignmentReference,
                IsDuplicateIgnored = true
            };
        }

        evt.OrganisationId = organisationId;
        evt.ServerReceiptUtc = DateTime.UtcNow;
        evt.IsDuplicateIgnored = false;
        _fieldEvents[key] = evt;
        return evt;
    }

    public IReadOnlyList<FieldAttendanceEventDto> ListFieldAttendance(int organisationId)
        => _fieldEvents.Values.Where(e => e.OrganisationId == organisationId).OrderByDescending(e => e.ServerReceiptUtc).ToList();

    // -------------------------------------------------------------------------
    // Stage 4: Education & Academic Workload
    // -------------------------------------------------------------------------
    public AcademicWorkloadAssignmentDto RecordWorkload(int organisationId, AcademicWorkloadAssignmentDto assignment)
    {
        assignment.OrganisationId = organisationId;
        assignment.AssignmentId = Interlocked.Increment(ref _nextAcademicId);
        _academicWorkloads[assignment.AssignmentId] = assignment;
        return assignment;
    }

    public async Task<ApprovedPayrollInputDto> ApproveAndEmitRemunerationAsync(
        int organisationId,
        int assignmentId,
        CancellationToken cancellationToken = default)
    {
        if (!_academicWorkloads.TryGetValue(assignmentId, out var wl) || wl.OrganisationId != organisationId)
            throw new KeyNotFoundException("Academic workload assignment not found for this organisation.");

        wl.IsVerifiedBySupervisor = true;
        wl.IsApprovedByAdmin = true;
        var key = $"ACAD:{organisationId}:{assignmentId}";
        wl.PayrollInputIdempotencyKey = key;

        return await _ledger.RecordApprovedInputAsync(new ApprovedPayrollInputDto
        {
            OrganisationId = organisationId,
            SourceModule = "AcademicWorkload",
            SourceRecordId = assignmentId.ToString(),
            IndividualId = wl.IndividualId,
            JobId = wl.JobId,
            ComponentCode = $"ACAD_{wl.WorkloadCategory.ToUpperInvariant()}",
            CalculationMethodCode = RemunerationMethodCodes.SessionRate,
            Quantity = wl.ApprovedUnits,
            Rate = wl.RatePerUnit,
            Amount = wl.TotalAmount,
            CurrencyCode = wl.CurrencyCode,
            EarningPeriodStart = DateTime.UtcNow.Date,
            EarningPeriodEnd = DateTime.UtcNow.Date,
            IdempotencyKey = key,
            IsApproved = true
        }, cancellationToken);
    }

    public IReadOnlyList<AcademicWorkloadAssignmentDto> ListWorkloads(int organisationId)
        => _academicWorkloads.Values.Where(w => w.OrganisationId == organisationId).ToList();

    // -------------------------------------------------------------------------
    // Stage 5: NGO Funding Allocations, Volunteers & Sales Commissions
    // -------------------------------------------------------------------------
    public IReadOnlyList<ProjectFundingAllocationDto> SetJobFundingAllocations(
        int organisationId,
        int jobId,
        IReadOnlyList<ProjectFundingAllocationDto> allocations)
    {
        var total = allocations.Sum(a => a.AllocationPercentage);
        if (total != 100.00m)
            throw new InvalidOperationException($"Project funding allocations for Job #{jobId} must total exactly 100.00% (actual: {total:0.00}%).");

        foreach (var a in allocations)
        {
            a.OrganisationId = organisationId;
            a.JobId = jobId;
        }
        _fundingAllocations[(organisationId, jobId)] = allocations;
        return allocations;
    }

    public IReadOnlyList<ProjectFundingAllocationDto> GetJobFundingAllocations(int organisationId, int jobId)
        => _fundingAllocations.TryGetValue((organisationId, jobId), out var list) ? list : [];

    public VolunteerRecordDto RegisterVolunteer(int organisationId, VolunteerRecordDto volunteer)
    {
        volunteer.OrganisationId = organisationId;
        volunteer.VolunteerId = Interlocked.Increment(ref _nextVolunteerId);
        // Volunteers are strictly separated from ordinary employee payroll.
        volunteer.IsExcludedFromEmployeePayroll = true;
        _volunteers[volunteer.VolunteerId] = volunteer;
        return volunteer;
    }

    public IReadOnlyList<VolunteerRecordDto> ListVolunteers(int organisationId)
        => _volunteers.Values.Where(v => v.OrganisationId == organisationId).ToList();

    public async Task<ApprovedPayrollInputDto?> RecordAndApproveCommissionAsync(
        int organisationId,
        SalesCommissionTransactionDto tx,
        CancellationToken cancellationToken = default)
    {
        // Cancelled or refunded sales transactions never generate payable commission inputs.
        if (tx.IsCancelledOrRefunded)
            return null;

        tx.OrganisationId = organisationId;
        tx.IsApproved = true;
        return await _ledger.RecordApprovedInputAsync(new ApprovedPayrollInputDto
        {
            OrganisationId = organisationId,
            SourceModule = "SalesCommission",
            SourceRecordId = tx.ExternalSaleReference,
            IndividualId = tx.IndividualId,
            JobId = tx.JobId,
            ComponentCode = "SALES_COMMISSION",
            CalculationMethodCode = RemunerationMethodCodes.Commission,
            Quantity = tx.SaleAmount,
            Rate = tx.CommissionRatePercent,
            Amount = tx.CommissionAmount,
            CurrencyCode = tx.CurrencyCode,
            EarningPeriodStart = DateTime.UtcNow.Date,
            EarningPeriodEnd = DateTime.UtcNow.Date,
            IdempotencyKey = $"COMM:{organisationId}:{tx.ExternalSaleReference}:{tx.JobId}",
            IsApproved = true
        }, cancellationToken);
    }
}
