using HRM.Application.Services.MultiIndustry;
using HRM.Core.DTOs.MultiIndustry;
using Xunit;

namespace HRM.Api.UnitTests.MultiIndustry;

public sealed class UniversalMultiIndustryTests
{
    [Fact]
    public void IndustryProfiles_SupportsAll19ProfilesAndPreservesGovernmentMigration()
    {
        var profiles = new IndustryProfileService();
        Assert.Equal(19, profiles.GetCatalog().Count);

        var govAssessment = profiles.AssessExistingOrganisation(1, isGovernmentEntity: true);
        Assert.Equal(IndustryProfileCodes.Government, govAssessment.RecommendedProfileCode);
        Assert.True(govAssessment.PreservesExistingPolicies);

        // Government-owned resort (multi-axis classification)
        var resort = profiles.AssignProfile(2, new OrganisationIndustryProfileDto
        {
            PrimaryProfileCode = IndustryProfileCodes.Resort,
            OwnershipType = "StateOwnedEnterprise",
            OperationalActivity = "Resort",
            OrganisationSize = "Enterprise"
        }, preserveExistingCapabilities: false);

        Assert.True(profiles.IsCapabilityEnabled(2, PlatformCapabilityKeys.HospitalityServiceCharge));
        Assert.True(profiles.IsCapabilityEnabled(2, PlatformCapabilityKeys.HospitalityAccommodation));

        // Small shop enables Simplified SME Workspace automatically
        var sme = profiles.AssignProfile(3, new OrganisationIndustryProfileDto
        {
            PrimaryProfileCode = IndustryProfileCodes.Sme,
            ComplexityLevel = ConfigurationComplexityLevel.Essential
        }, preserveExistingCapabilities: false);
        Assert.True(sme.SimplifiedNavigationEnabled);
    }

    [Fact]
    public async Task Hospitality_ServiceCharge_Accommodation_CrewCerts_And_FieldAttendance()
    {
        var ledger = new CompensationInputLedgerService();
        var hosp = new IndustryExtensionsService(ledger);

        // 1. Service charge distribution -> idempotent payroll inputs
        var sc = hosp.CreateServiceChargePeriod(10, new ServiceChargePeriodDto
        {
            OperationalLocation = "Atoll Resort Island",
            PeriodStart = new DateTime(2026, 11, 1),
            PeriodEnd = new DateTime(2026, 11, 30),
            CurrencyCode = "USD",
            TotalCollectedAmount = 100000m,
            EligibleDistributionAmount = 90000m
        });

        var distributed = await hosp.CalculateAndApproveServiceChargeAsync(10, sc.PeriodId,
        [
            (IndividualId: 1, JobId: 101, Units: 30m),
            (IndividualId: 2, JobId: 102, Units: 15m)
        ]);
        Assert.Equal("Distributed", distributed.ApprovalStatus);
        Assert.Equal(60000m, distributed.DistributionItems[0].CalculatedAmount);
        Assert.Equal(30000m, distributed.DistributionItems[1].CalculatedAmount);

        // Duplicate distribution blocked
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            hosp.CalculateAndApproveServiceChargeAsync(10, sc.PeriodId, [(1, 101, 30m)]));

        // 2. Accommodation prevents double-booking occupied bed
        var room = hosp.SaveRoom(10, new AccommodationRoomDto { BuildingName = "Block A", RoomNumber = "101", BedCapacity = 1 });
        hosp.AssignBed(10, room.RoomId, individualId: 1, jobId: 101);
        Assert.Throws<InvalidOperationException>(() => hosp.AssignBed(10, room.RoomId, individualId: 2, jobId: 102));

        // 3. Marine/Tourism trip blocks crew without valid verified certification
        hosp.SaveCrewCertification(10, new CrewCertificationDto
        {
            IndividualId = 1, CertificateType = "DiveInstructor", IssuingAuthority = "PADI", CertificateNumber = "DI-99",
            IssueDate = new DateTime(2025, 1, 1), ExpiryDate = new DateTime(2027, 1, 1), IsVerified = true
        });
        Assert.Throws<InvalidOperationException>(() => hosp.ScheduleTrip(10, new TourismTripDto
        {
            TripType = "Diving", VesselReference = "DHONI-1", ScheduledStartUtc = new DateTime(2026, 12, 10), ScheduledEndUtc = new DateTime(2026, 12, 10, 14, 0, 0),
            TripAllowanceRate = 75m, AssignedCrewIndividualIds = [2]
        }, requiredCertificateType: "DiveInstructor"));

        var trip = hosp.ScheduleTrip(10, new TourismTripDto
        {
            TripType = "Diving", VesselReference = "DHONI-1", ScheduledStartUtc = new DateTime(2026, 12, 10), ScheduledEndUtc = new DateTime(2026, 12, 10, 14, 0, 0),
            TripAllowanceRate = 75m, AssignedCrewIndividualIds = [1]
        }, requiredCertificateType: "DiveInstructor");
        var tripInputs = await hosp.CompleteTripAndEmitAllowancesAsync(10, trip.TripId, jobIdFallback: 101);
        Assert.Single(tripInputs);
        Assert.Equal(75m, tripInputs[0].Amount);

        // 4. Mobile/field attendance deduplicates replayed offline events
        var evt1 = hosp.IngestFieldAttendance(10, new FieldAttendanceEventDto { EventId = "OFFLINE-EVT-1", IndividualId = 1, JobId = 101, DeviceId = "DEV-1", CapturedOffline = true, GeofenceVerified = true });
        var evt2 = hosp.IngestFieldAttendance(10, new FieldAttendanceEventDto { EventId = "OFFLINE-EVT-1", IndividualId = 1, JobId = 101, DeviceId = "DEV-1", CapturedOffline = true, GeofenceVerified = true });
        Assert.False(evt1.IsDuplicateIgnored);
        Assert.True(evt2.IsDuplicateIgnored);
    }

    [Fact]
    public async Task Education_MultiRateLecturerRemuneration_MatchesExactExpectedTotalAndPreventsDoublePay()
    {
        var ledger = new CompensationInputLedgerService();
        var academic = new IndustryExtensionsService(ledger);

        // Matches illustrative calculation: 12*450 + 16*500 + 4*250 + 6*200 = 15,600 MVR
        var w1 = academic.RecordWorkload(20, new AcademicWorkloadAssignmentDto { IndividualId = 50, JobId = 500, WorkloadCategory = "Lecture", ApprovedUnits = 12m, RatePerUnit = 450m });
        var w2 = academic.RecordWorkload(20, new AcademicWorkloadAssignmentDto { IndividualId = 50, JobId = 500, WorkloadCategory = "Practical", ApprovedUnits = 16m, RatePerUnit = 500m });
        var w3 = academic.RecordWorkload(20, new AcademicWorkloadAssignmentDto { IndividualId = 50, JobId = 500, WorkloadCategory = "ExamSupervision", ApprovedUnits = 4m, RatePerUnit = 250m });
        var w4 = academic.RecordWorkload(20, new AcademicWorkloadAssignmentDto { IndividualId = 50, JobId = 500, WorkloadCategory = "Marking", ApprovedUnits = 6m, RatePerUnit = 200m });

        foreach (var id in new[] { w1.AssignmentId, w2.AssignmentId, w3.AssignmentId, w4.AssignmentId })
        {
            await academic.ApproveAndEmitRemunerationAsync(20, id);
        }
        // Re-approving same assignment must remain idempotent
        await academic.ApproveAndEmitRemunerationAsync(20, w1.AssignmentId);

        var consumed = await ledger.ConsumeInputsForPayrollRunAsync(20, payrollRunId: 901);
        Assert.Equal(4, consumed.Count);
        Assert.Equal(15600m, consumed.Sum(c => c.Amount));

        // Second payroll run cannot double-pay already consumed inputs
        var secondRun = await ledger.ConsumeInputsForPayrollRunAsync(20, payrollRunId: 902);
        Assert.Empty(secondRun);
    }

    [Fact]
    public async Task NgoFunding_Volunteers_SalesCommissions_And_Expatriates_EnforceBusinessRules()
    {
        var ledger = new CompensationInputLedgerService();
        var ngoRetail = new IndustryExtensionsService(ledger);

        // NGO 50/30/20 funding split succeeds; 50/30 fails
        Assert.Throws<InvalidOperationException>(() => ngoRetail.SetJobFundingAllocations(30, 700,
        [
            new() { DonorOrGrantCode = "ALPHA", ProjectCode = "P1", AllocationPercentage = 50m },
            new() { DonorOrGrantCode = "BETA", ProjectCode = "P2", AllocationPercentage = 30m }
        ]));

        var splits = ngoRetail.SetJobFundingAllocations(30, 700,
        [
            new() { DonorOrGrantCode = "ALPHA", ProjectCode = "P1", AllocationPercentage = 50m },
            new() { DonorOrGrantCode = "BETA", ProjectCode = "P2", AllocationPercentage = 30m },
            new() { DonorOrGrantCode = "CORE", ProjectCode = "CORE", AllocationPercentage = 20m }
        ]);
        Assert.Equal(3, splits.Count);

        // Volunteer is strictly excluded from employee payroll
        var vol = ngoRetail.RegisterVolunteer(30, new VolunteerRecordDto { IndividualId = 80, ProgrammeName = "Reef Restoration", LoggedHours = 12m, IsExcludedFromEmployeePayroll = false });
        Assert.True(vol.IsExcludedFromEmployeePayroll);

        // Cancelled retail sale produces no commission; valid sale produces approved input
        var cancelled = await ngoRetail.RecordAndApproveCommissionAsync(40, new SalesCommissionTransactionDto { IndividualId = 90, JobId = 900, ExternalSaleReference = "POS-1", SaleAmount = 10000m, CommissionRatePercent = 5m, IsCancelledOrRefunded = true });
        Assert.Null(cancelled);

        var validComm = await ngoRetail.RecordAndApproveCommissionAsync(40, new SalesCommissionTransactionDto { IndividualId = 90, JobId = 900, ExternalSaleReference = "POS-2", SaleAmount = 10000m, CommissionRatePercent = 5m });
        Assert.NotNull(validComm);
        Assert.Equal(500m, validComm!.Amount);

        // Expatriate expiring permit alert
        ledger.SaveRecord(10, new ExpatriateRecordDto
        {
            IndividualId = 5, JobId = 105, Nationality = "LK", PassportNumber = "P123", PassportExpiryDate = DateTime.UtcNow.Date.AddYears(2),
            WorkPermitReference = "WP-55", WorkPermitExpiryDate = DateTime.UtcNow.Date.AddDays(20), SponsoringOrganisation = "Atoll Resort"
        });
        Assert.Single(ledger.GetExpiringPermits(10, withinDays: 30));
    }

    [Fact]
    public void EfCoreMigration_EmbedsAllFourAdditiveSqlScripts()
    {
        var apiAssembly = typeof(HRM.Migrations.PeopleAxisEnterprisePlatformAndMultiIndustry).Assembly;
        var expected = new[]
        {
            "HRM.Database.Scripts.20261205_PeopleAxisSaaSPlatform.sql",
            "HRM.Database.Scripts.20261205_EnterpriseIntegrationHub.sql",
            "HRM.Database.Scripts.20261205_SoeCommercialEmploymentFramework.sql",
            "HRM.Database.Scripts.20261205_UniversalMultiIndustryHCM.sql"
        };

        foreach (var resource in expected)
        {
            using var stream = apiAssembly.GetManifestResourceStream(resource);
            Assert.NotNull(stream);
            Assert.True(stream!.Length > 100);
        }
    }
}
