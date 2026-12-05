using System.Collections.Concurrent;
using HRM.Application.Interfaces.MultiIndustry;
using HRM.Core.DTOs.MultiIndustry;

namespace HRM.Application.Services.MultiIndustry;

public sealed class IndustryProfileService : IIndustryProfileService
{
    private readonly ConcurrentDictionary<int, OrganisationIndustryProfileDto> _orgProfiles = new();

    private static readonly string[] CoreCaps =
    [
        PlatformCapabilityKeys.CoreEmployees,
        PlatformCapabilityKeys.CoreOrganisations,
        PlatformCapabilityKeys.CorePositions,
        PlatformCapabilityKeys.TimeAttendance,
        PlatformCapabilityKeys.TimeWorkPlanning,
        PlatformCapabilityKeys.PayrollProcessing,
        PlatformCapabilityKeys.ComplianceManagement
    ];

    private static readonly IReadOnlyList<IndustryProfileDescriptor> Catalog =
    [
        new(IndustryProfileCodes.Government, "Government Ministry / Office", "Public administration with Civil Service frameworks and structured approvals.", null, [..CoreCaps, PlatformCapabilityKeys.TimeFieldAttendance, PlatformCapabilityKeys.IntegrationsSap], [PlatformCapabilityKeys.CorporateBenefits]),
        new(IndustryProfileCodes.IndependentAuthority, "Independent Authority", "Statutory independent institutions with configurable public-sector governance.", IndustryProfileCodes.Government, [..CoreCaps, PlatformCapabilityKeys.IntegrationsSap], [PlatformCapabilityKeys.CorporateBenefits]),
        new(IndustryProfileCodes.LocalCouncil, "Island, Atoll & City Council", "Local council workforce with administrative, public works, and field teams.", IndustryProfileCodes.Government, [..CoreCaps, PlatformCapabilityKeys.TimeFieldAttendance, PlatformCapabilityKeys.NgoFundingAllocations], [PlatformCapabilityKeys.IntegrationsSap]),
        new(IndustryProfileCodes.Soe, "State-Owned Enterprise (SOE)", "Commercially operated government-owned corporation with salary bands, cost centres, and ERP.", null, [..CoreCaps, PlatformCapabilityKeys.CorporateBenefits, PlatformCapabilityKeys.CorporateGroupManagement, PlatformCapabilityKeys.PayrollCommissions, PlatformCapabilityKeys.IntegrationsSap], [PlatformCapabilityKeys.HospitalityServiceCharge]),
        new(IndustryProfileCodes.Corporate, "Corporate / Public & Private Company", "Commercial enterprise supporting flexible compensation, benefits, and corporate groups.", null, [..CoreCaps, PlatformCapabilityKeys.CorporateBenefits, PlatformCapabilityKeys.CorporateGroupManagement, PlatformCapabilityKeys.PayrollCommissions], [PlatformCapabilityKeys.IntegrationsSap, PlatformCapabilityKeys.IntegrationsBanking]),
        new(IndustryProfileCodes.Hospitality, "Hospitality", "Hotels, resorts, and guest services with rotating shifts, service charge, and accommodation.", null, [..CoreCaps, PlatformCapabilityKeys.PayrollHourlyCompensation, PlatformCapabilityKeys.HospitalityServiceCharge, PlatformCapabilityKeys.HospitalityAccommodation, PlatformCapabilityKeys.HospitalityTransport, PlatformCapabilityKeys.HospitalityMeals], [PlatformCapabilityKeys.TourismTripAssignments, PlatformCapabilityKeys.MarineCrewManagement]),
        new(IndustryProfileCodes.Resort, "Resort", "Island resort operations combining shifts, service charge, staff housing, ferry manifests, and marine crew.", IndustryProfileCodes.Hospitality, [..CoreCaps, PlatformCapabilityKeys.PayrollHourlyCompensation, PlatformCapabilityKeys.HospitalityServiceCharge, PlatformCapabilityKeys.HospitalityAccommodation, PlatformCapabilityKeys.HospitalityTransport, PlatformCapabilityKeys.HospitalityMeals, PlatformCapabilityKeys.TourismTripAssignments, PlatformCapabilityKeys.MarineCrewManagement], [PlatformCapabilityKeys.IntegrationsSap]),
        new(IndustryProfileCodes.Hotel, "Hotel", "Urban/city hotel operations with shift rosters, service charge, and meal plans.", IndustryProfileCodes.Hospitality, [..CoreCaps, PlatformCapabilityKeys.PayrollHourlyCompensation, PlatformCapabilityKeys.HospitalityServiceCharge, PlatformCapabilityKeys.HospitalityMeals], [PlatformCapabilityKeys.HospitalityAccommodation]),
        new(IndustryProfileCodes.Guesthouse, "Guesthouse", "Small hospitality establishment with simplified workspace and service charge support.", IndustryProfileCodes.Hospitality, [..CoreCaps, PlatformCapabilityKeys.HospitalityServiceCharge, PlatformCapabilityKeys.SimplifiedWorkspace], [PlatformCapabilityKeys.TourismTripAssignments], SimplifiedWorkspaceDefault: true),
        new(IndustryProfileCodes.Tourism, "Tour Operator & Excursions", "Excursion, diving, and safari operators with trip assignments, crew certifications, and field attendance.", null, [..CoreCaps, PlatformCapabilityKeys.TimeFieldAttendance, PlatformCapabilityKeys.TourismTripAssignments, PlatformCapabilityKeys.MarineCrewManagement, PlatformCapabilityKeys.PayrollHourlyCompensation], [PlatformCapabilityKeys.HospitalityServiceCharge]),
        new(IndustryProfileCodes.Marine, "Marine Workforce", "Vessel crew, maritime transport, and marine logistics with certification-gated assignments.", IndustryProfileCodes.Tourism, [..CoreCaps, PlatformCapabilityKeys.TimeFieldAttendance, PlatformCapabilityKeys.MarineCrewManagement, PlatformCapabilityKeys.TourismTripAssignments], [PlatformCapabilityKeys.HospitalityAccommodation]),
        new(IndustryProfileCodes.Education, "Education & Training", "Universities, colleges, schools, and pre-schools with academic workloads and lecturer pay.", null, [..CoreCaps, PlatformCapabilityKeys.EducationAcademicWorkload, PlatformCapabilityKeys.EducationLecturerRemuneration, PlatformCapabilityKeys.EducationSubstituteTeaching, PlatformCapabilityKeys.PayrollSessionCompensation], [PlatformCapabilityKeys.TimeFieldAttendance]),
        new(IndustryProfileCodes.University, "University / Higher Education", "Higher education with faculty workloads, visiting lecturers, exam supervision, and marking claims.", IndustryProfileCodes.Education, [..CoreCaps, PlatformCapabilityKeys.EducationAcademicWorkload, PlatformCapabilityKeys.EducationLecturerRemuneration, PlatformCapabilityKeys.PayrollSessionCompensation], [PlatformCapabilityKeys.NgoFundingAllocations]),
        new(IndustryProfileCodes.School, "School", "Primary and secondary schools with academic calendars and substitute teacher workflows.", IndustryProfileCodes.Education, [..CoreCaps, PlatformCapabilityKeys.EducationAcademicWorkload, PlatformCapabilityKeys.EducationSubstituteTeaching], [PlatformCapabilityKeys.PayrollSessionCompensation]),
        new(IndustryProfileCodes.Preschool, "Pre-School", "Early childhood centres with simplified scheduling and substitute coverage.", IndustryProfileCodes.Education, [..CoreCaps, PlatformCapabilityKeys.EducationSubstituteTeaching, PlatformCapabilityKeys.SimplifiedWorkspace], [], SimplifiedWorkspaceDefault: true),
        new(IndustryProfileCodes.Ngo, "Non-Governmental Organisation (NGO)", "Grant-funded organisations with multi-donor payroll splits and non-payroll volunteer registries.", null, [..CoreCaps, PlatformCapabilityKeys.NgoFundingAllocations, PlatformCapabilityKeys.NgoVolunteers, PlatformCapabilityKeys.TimeFieldAttendance], [PlatformCapabilityKeys.CorporateBenefits]),
        new(IndustryProfileCodes.Retail, "Retail & Multi-Branch Shops", "Branch-level retail workforce with hourly/daily wages, shift swaps, and sales commissions.", null, [..CoreCaps, PlatformCapabilityKeys.RetailBranchWorkforce, PlatformCapabilityKeys.PayrollHourlyCompensation, PlatformCapabilityKeys.PayrollCommissions], [PlatformCapabilityKeys.SimplifiedWorkspace]),
        new(IndustryProfileCodes.Sme, "Small & Medium Enterprise (SME)", "Streamlined simplified navigation for small businesses and shops.", null, [PlatformCapabilityKeys.CoreEmployees, PlatformCapabilityKeys.TimeAttendance, PlatformCapabilityKeys.PayrollProcessing, PlatformCapabilityKeys.PayrollHourlyCompensation, PlatformCapabilityKeys.SimplifiedWorkspace], [PlatformCapabilityKeys.PayrollCommissions], SimplifiedWorkspaceDefault: true),
        new(IndustryProfileCodes.Custom, "Custom Organisation Profile", "Fully customisable capability selection without industry presets.", null, [..CoreCaps], [])
    ];

    public IReadOnlyList<IndustryProfileDescriptor> GetCatalog() => Catalog;

    public OrganisationIndustryProfileDto GetOrganisationProfile(int organisationId)
    {
        if (_orgProfiles.TryGetValue(organisationId, out var existing))
            return existing;

        return new OrganisationIndustryProfileDto
        {
            OrganisationId = organisationId,
            PrimaryProfileCode = IndustryProfileCodes.Government,
            EnabledCapabilities = new HashSet<string>(CoreCaps, StringComparer.OrdinalIgnoreCase)
        };
    }

    public OrganisationIndustryProfileDto AssignProfile(
        int organisationId,
        OrganisationIndustryProfileDto profile,
        bool preserveExistingCapabilities = true)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        ArgumentNullException.ThrowIfNull(profile);

        var descriptor = Catalog.FirstOrDefault(p => p.ProfileCode.Equals(profile.PrimaryProfileCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Unknown industry profile '{profile.PrimaryProfileCode}'.");

        var mergedCaps = new HashSet<string>(profile.EnabledCapabilities, StringComparer.OrdinalIgnoreCase);
        if (preserveExistingCapabilities && _orgProfiles.TryGetValue(organisationId, out var existing))
        {
            foreach (var cap in existing.EnabledCapabilities) mergedCaps.Add(cap);
        }

        foreach (var rec in descriptor.RecommendedCapabilities)
        {
            mergedCaps.Add(rec);
        }

        profile.OrganisationId = organisationId;
        profile.PrimaryProfileCode = descriptor.ProfileCode;
        profile.EnabledCapabilities = mergedCaps;
        profile.SimplifiedNavigationEnabled = profile.SimplifiedNavigationEnabled ||
            descriptor.SimplifiedWorkspaceDefault ||
            profile.ComplexityLevel == ConfigurationComplexityLevel.Essential;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        _orgProfiles[organisationId] = profile;
        return profile;
    }

    public bool IsCapabilityEnabled(int organisationId, string capabilityKey)
        => GetOrganisationProfile(organisationId).EnabledCapabilities.Contains(capabilityKey);

    public IndustryMigrationAssessmentDto AssessExistingOrganisation(int organisationId, bool isGovernmentEntity)
    {
        var recommended = isGovernmentEntity ? IndustryProfileCodes.Government : IndustryProfileCodes.Corporate;
        var descriptor = Catalog.Single(c => c.ProfileCode == recommended);

        return new IndustryMigrationAssessmentDto
        {
            OrganisationId = organisationId,
            RecommendedProfileCode = recommended,
            PreservesExistingPolicies = true,
            RecommendedCapabilitiesToEnable = descriptor.RecommendedCapabilities.ToList(),
            Notes =
            [
                isGovernmentEntity
                    ? "Government organisation detected: Civil Service baseline preserved; commercial/hospitality modules remain disabled."
                    : "Commercial organisation detected: recommended Corporate profile; administrator approval required before activation."
            ]
        };
    }
}
