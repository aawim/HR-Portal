using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HRM.Core.Constants;
using HRM.OrganisationProvisioning.Contracts;

namespace HRM.OrganisationProvisioning.Industries;

public static class ProvisioningSeedCatalogue
{
    public static List<IndustryDto> BuildIndustries() =>
    [
        new() { IndustryId = 1, Code = "GOVERNMENT", Name = "Government and Public Administration", Description = "Ministries, authorities, independent institutions, and public agencies.", SupportedOperatingModels = ["STANDARD_OFFICE", "FIELD_OPERATIONS", "MIXED_MODEL"], RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 101, ParentIndustryId = 1, Code = "MINISTRY", Name = "Ministry", Description = "Central government ministry.", RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 102, ParentIndustryId = 1, Code = "GOV_AUTHORITY", Name = "Government Authority", Description = "Statutory regulatory or service authority.", RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 2, Code = "LOCAL_GOV", Name = "Local Government", Description = "City, Atoll, and Island Councils.", SupportedOperatingModels = ["STANDARD_OFFICE", "FIELD_OPERATIONS"], RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 201, ParentIndustryId = 2, Code = "CITY_COUNCIL", Name = "City Council", RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 202, ParentIndustryId = 2, Code = "ISLAND_COUNCIL", Name = "Island Council", RecommendedPackCodes = ["GOVERNMENT_ESSENTIALS"] },
        new() { IndustryId = 3, Code = "HEALTHCARE", Name = "Healthcare", Description = "Hospitals, health centres, clinics, laboratories, pharmacies, and EMS.", SupportedOperatingModels = ["CONTINUOUS_24X7", "ROTATING_SHIFT", "ON_CALL_OPS", "EMERGENCY_RESPONSE", "MIXED_MODEL"], RecommendedPackCodes = ["HEALTHCARE_ESSENTIALS", "EMERGENCY_ONCALL"] },
        new() { IndustryId = 301, ParentIndustryId = 3, Code = "HOSPITAL", Name = "Hospital", RecommendedPackCodes = ["HEALTHCARE_ESSENTIALS", "SECURITY_OPERATIONS"] },
        new() { IndustryId = 302, ParentIndustryId = 3, Code = "CLINIC", Name = "Clinic & Health Centre", RecommendedPackCodes = ["HEALTHCARE_ESSENTIALS"] },
        new() { IndustryId = 4, Code = "HOSPITALITY", Name = "Hospitality and Tourism", Description = "Resorts, hotels, guesthouses, tour operators, excursions, and liveaboards.", SupportedOperatingModels = ["CONTINUOUS_24X7", "SEVEN_DAY_OPS", "SEASONAL_WORKFORCE", "ROTATING_SHIFT"], RecommendedPackCodes = ["HOSPITALITY_OPERATIONS"] },
        new() { IndustryId = 401, ParentIndustryId = 4, Code = "RESORT", Name = "Resort", RecommendedPackCodes = ["HOSPITALITY_OPERATIONS", "SECURITY_OPERATIONS"] },
        new() { IndustryId = 402, ParentIndustryId = 4, Code = "HOTEL", Name = "Hotel & Guesthouse", RecommendedPackCodes = ["HOSPITALITY_OPERATIONS"] },
        new() { IndustryId = 5, Code = "EDUCATION", Name = "Education", Description = "Preschools, schools, colleges, universities, and training institutions.", SupportedOperatingModels = ["STANDARD_OFFICE", "FLEXIBLE_HOURS", "SEASONAL_WORKFORCE"], RecommendedPackCodes = ["EDUCATION_ESSENTIALS"] },
        new() { IndustryId = 6, Code = "CORPORATE", Name = "Corporate & SOE", Description = "Private companies, state-owned enterprises, holding companies, and tech firms.", SupportedOperatingModels = ["STANDARD_OFFICE", "FLEXIBLE_HOURS", "HYBRID_WORK", "REMOTE_WORK", "PROJECT_BASED", "MIXED_MODEL"], RecommendedPackCodes = ["CORPORATE_SOE"] },
        new() { IndustryId = 601, ParentIndustryId = 6, Code = "SOE", Name = "State-Owned Enterprise", RecommendedPackCodes = ["CORPORATE_SOE"] },
        new() { IndustryId = 602, ParentIndustryId = 6, Code = "PRIVATE_CO", Name = "Private Company", RecommendedPackCodes = ["CORPORATE_SOE"] },
        new() { IndustryId = 7, Code = "RETAIL", Name = "Retail and Commercial", Description = "Retail shops, supermarkets, shopping centres, wholesale, and restaurants.", SupportedOperatingModels = ["SEVEN_DAY_OPS", "ROTATING_SHIFT", "SEASONAL_WORKFORCE"], RecommendedPackCodes = ["RETAIL_OPERATIONS"] },
        new() { IndustryId = 8, Code = "SECURITY", Name = "Security and Protective Services", Description = "Security companies, patrol operations, and emergency response.", SupportedOperatingModels = ["CONTINUOUS_24X7", "ROTATING_SHIFT", "EMERGENCY_RESPONSE"], RecommendedPackCodes = ["SECURITY_OPERATIONS"] },
        new() { IndustryId = 9, Code = "TRANSPORT", Name = "Transport and Logistics", Description = "Marine transport, aviation, logistics, and delivery services.", SupportedOperatingModels = ["SEVEN_DAY_OPS", "FIELD_OPERATIONS", "ROTATING_SHIFT"], RecommendedPackCodes = ["TRANSPORT_LOGISTICS"] },
        new() { IndustryId = 10, Code = "MANUFACTURING", Name = "Manufacturing and Industrial", Description = "Production plants, engineering, maintenance, and construction.", SupportedOperatingModels = ["CONTINUOUS_24X7", "ROTATING_SHIFT", "PROJECT_BASED"], RecommendedPackCodes = ["MANUFACTURING_INDUSTRIAL"] },
        new() { IndustryId = 11, Code = "NGO", Name = "Non-Governmental Organisations", Description = "NGOs, charities, and community organisations.", SupportedOperatingModels = ["STANDARD_OFFICE", "FIELD_OPERATIONS", "PROJECT_BASED", "FLEXIBLE_HOURS"], RecommendedPackCodes = ["NGO_FIELD"] },
        new() { IndustryId = 12, Code = "RELIGIOUS", Name = "Religious Institutions", Description = "Mosque administration and prayer-based religious services.", SupportedOperatingModels = ["SEVEN_DAY_OPS", "MIXED_MODEL"], RecommendedPackCodes = ["RELIGIOUS_SERVICES"] },
        new() { IndustryId = 13, Code = "GENERAL", Name = "General and Custom", Description = "Neutral starter classification for bespoke organisations.", SupportedOperatingModels = ["STANDARD_OFFICE", "FLEXIBLE_HOURS", "MIXED_MODEL"], RecommendedPackCodes = ["GENERAL_ORG"] }
    ];

    public static List<OperatingModelDto> BuildOperatingModels() =>
    [
        new() { Code = "STANDARD_OFFICE", Name = "Standard Office Hours", Description = "Fixed working days and standard business hours." },
        new() { Code = "SIX_DAY_WEEK", Name = "Six-Day Work Week", Description = "Six operational days per week with one scheduled rest day." },
        new() { Code = "SEVEN_DAY_OPS", Name = "Seven-Day Operations", Description = "Daily customer-facing operations with staggered employee rest days.", SupportsShifts = true },
        new() { Code = "CONTINUOUS_24X7", Name = "Continuous 24/7 Operations", Description = "Continuous staffing, rotating shifts, and overnight cross-midnight coverage.", Supports24x7 = true, SupportsShifts = true },
        new() { Code = "ROTATING_SHIFT", Name = "Rotating Shift Operations", Description = "Cyclic shift rotations across morning, evening, night, and off-duty blocks.", SupportsShifts = true },
        new() { Code = "FLEXIBLE_HOURS", Name = "Flexible Working Hours", Description = "Flexible arrival and departure around configurable core hours.", SupportsFlexible = true },
        new() { Code = "HYBRID_WORK", Name = "Hybrid Work", Description = "Scheduled blend of on-site office days and remote work days.", SupportsFlexible = true },
        new() { Code = "REMOTE_WORK", Name = "Remote Work", Description = "Location-independent workforce with digital attendance verification.", SupportsFlexible = true },
        new() { Code = "SEASONAL_WORKFORCE", Name = "Seasonal Workforce", Description = "Peak and off-peak scheduling for resorts, tourism, and retail.", SupportsShifts = true },
        new() { Code = "FIELD_OPERATIONS", Name = "Field Operations", Description = "Out-of-office site, island, marine, and community outreach work." },
        new() { Code = "PROJECT_BASED", Name = "Project-Based Work", Description = "Milestone and project-assigned workforce schedules.", SupportsFlexible = true },
        new() { Code = "APPOINTMENT_BASED", Name = "Appointment-Based Work", Description = "Session and appointment-driven clinical, academic, or consultancy work.", SupportsFlexible = true },
        new() { Code = "ON_CALL_OPS", Name = "On-Call Operations", Description = "Official hours combined with standby and callout duties." },
        new() { Code = "EMERGENCY_RESPONSE", Name = "Emergency Response", Description = "Rapid mobilisation and emergency duty assignments.", Supports24x7 = true, SupportsShifts = true },
        new() { Code = "MIXED_MODEL", Name = "Mixed Operating Model", Description = "Different departments operate under distinct work arrangements.", Supports24x7 = true, SupportsShifts = true, SupportsFlexible = true }
    ];

    public static List<GlobalTemplateDto> BuildGlobalTemplates()
    {
        var id = 1L;
        GlobalTemplateDto Make(
            string code, string name, string desc, TemplateCategory cat,
            string[] industries, string[] models, Dictionary<string, string> settings,
            string? featureKey = null, bool requiresConfirmation = false)
        {
            var gid = id++;
            return new GlobalTemplateDto
            {
                GlobalTemplateId = gid,
                TemplateCode = code,
                TemplateName = name,
                Description = desc,
                Category = cat,
                ApplicableIndustryCodes = [.. industries],
                ApplicableOperatingModels = [.. models],
                RequiredFeatureKey = featureKey,
                RequiresConfirmation = requiresConfirmation,
                CurrentPublishedVersion = 1,
                Versions =
                [
                    new GlobalTemplateVersionDto
                    {
                        VersionId = gid * 100 + 1,
                        GlobalTemplateId = gid,
                        VersionNumber = 1,
                        Status = TemplateLifecycleStatus.Published,
                        ReleaseNotes = "Initial PeopleAxis starter release.",
                        Settings = new Dictionary<string, string>(settings, StringComparer.OrdinalIgnoreCase),
                        ContentChecksum = ComputeChecksum(settings),
                        PublishedAtUtc = DateTime.UtcNow
                    }
                ]
            };
        }

        return
        [
            // --- Healthcare & Shared Shift Work Templates (Matches Mockup 1) ---
            Make("WT_MORNING_SHIFT", "Morning Shift", "Standard 8-hour morning clinical and operational shift.", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "HOSPITALITY", "MANUFACTURING", "SECURITY"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "07:00", ["EndTime"] = "15:00", ["CrossesMidnight"] = "false", ["BreakDuration"] = "30 minutes", ["GracePeriod"] = "5 minutes", ["ShiftColor"] = "blue" },
                FeatureKeys.TimeAttendance),
            Make("WT_EVENING_SHIFT", "Evening Shift", "Standard 8-hour afternoon/evening shift.", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "HOSPITALITY", "MANUFACTURING", "RETAIL"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "15:00", ["EndTime"] = "23:00", ["CrossesMidnight"] = "false", ["BreakDuration"] = "30 minutes", ["GracePeriod"] = "5 minutes", ["ShiftColor"] = "amber" },
                FeatureKeys.TimeAttendance),
            Make("WT_NIGHT_SHIFT", "Night Shift", "Overnight 8-hour shift crossing midnight (+1 day).", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "HOSPITALITY", "SECURITY", "MANUFACTURING"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "23:00", ["EndTime"] = "07:00", ["CrossesMidnight"] = "true", ["BreakDuration"] = "30 minutes", ["GracePeriod"] = "5 minutes", ["ShiftColor"] = "indigo" },
                FeatureKeys.TimeAttendance),
            Make("WT_ADMIN_HOURS", "Administrative", "Standard 6-hour official administrative work schedule.", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "GOVERNMENT", "EDUCATION", "GENERAL"], ["STANDARD_OFFICE"],
                new() { ["StartTime"] = "08:00", ["EndTime"] = "14:00", ["CrossesMidnight"] = "false", ["BreakDuration"] = "30 minutes", ["GracePeriod"] = "10 minutes", ["ShiftColor"] = "teal" },
                FeatureKeys.TimeAttendance),
            Make("WT_LONG_DAY", "Long Day", "Extended 12-hour day shift for clinical and security operations.", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "SECURITY"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "07:00", ["EndTime"] = "19:00", ["CrossesMidnight"] = "false", ["BreakDuration"] = "60 minutes", ["GracePeriod"] = "5 minutes", ["ShiftColor"] = "teal" },
                FeatureKeys.TimeAttendance),
            Make("WT_LONG_NIGHT", "Long Night", "Extended 12-hour overnight shift crossing midnight (+1 day).", TemplateCategory.WorkTemplate,
                ["HEALTHCARE", "SECURITY"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "19:00", ["EndTime"] = "07:00", ["CrossesMidnight"] = "true", ["BreakDuration"] = "60 minutes", ["GracePeriod"] = "5 minutes", ["ShiftColor"] = "indigo" },
                FeatureKeys.TimeAttendance),
            Make("WT_ONCALL_DUTY", "On-call Duty", "Configurable standby and emergency callout duty arrangement.", TemplateCategory.DutyTemplate,
                ["HEALTHCARE", "CORPORATE", "MANUFACTURING"], ["ON_CALL_OPS", "EMERGENCY_RESPONSE"],
                new() { ["StartTime"] = "Configurable", ["EndTime"] = "Configurable", ["DutyType"] = "OnCall", ["RequiresCalloutLog"] = "true", ["ShiftColor"] = "purple" },
                FeatureKeys.TimeAttendance),

            // --- Corporate, Hospitality, Government, Education, Retail, Transport, Religious ---
            Make("WT_CORP_8H", "Corporate Standard 8h", "Standard 8-hour office workday with flexible arrival window.", TemplateCategory.WorkTemplate,
                ["CORPORATE", "NGO", "GENERAL"], ["STANDARD_OFFICE", "HYBRID_WORK"],
                new() { ["StartTime"] = "08:30", ["EndTime"] = "16:30", ["CrossesMidnight"] = "false", ["BreakDuration"] = "60 minutes", ["GracePeriod"] = "15 minutes", ["ShiftColor"] = "teal" },
                FeatureKeys.TimeAttendance),
            Make("WT_SPLIT_FB", "F&B Split Shift", "Hospitality food & beverage split shift (breakfast/lunch + dinner).", TemplateCategory.WorkTemplate,
                ["HOSPITALITY", "RETAIL"], ["SEVEN_DAY_OPS", "SEASONAL_WORKFORCE"],
                new() { ["StartTime"] = "07:00", ["EndTime"] = "22:00", ["SplitBreak"] = "14:00-18:00", ["CrossesMidnight"] = "false", ["ShiftColor"] = "amber" },
                FeatureKeys.TimeAttendance),
            Make("WT_GOV_RAMADAN", "Ramadan Official Hours", "Configurable reduced working-hour schedule for Ramadan.", TemplateCategory.WorkTemplate,
                ["GOVERNMENT", "LOCAL_GOV", "CORPORATE"], ["STANDARD_OFFICE"],
                new() { ["StartTime"] = "09:00", ["EndTime"] = "13:00", ["CrossesMidnight"] = "false", ["SeasonalTag"] = "Ramadan", ["ShiftColor"] = "teal" },
                FeatureKeys.TimeAttendance),
            Make("WT_EDU_TEACHING", "School Morning Session", "Academic morning teaching and preparation session.", TemplateCategory.WorkTemplate,
                ["EDUCATION"], ["STANDARD_OFFICE", "SEASONAL_WORKFORCE"],
                new() { ["StartTime"] = "07:15", ["EndTime"] = "13:15", ["CrossesMidnight"] = "false", ["ShiftColor"] = "blue" },
                FeatureKeys.TimeAttendance),
            Make("WT_RETAIL_OPENING", "Retail Opening Shift", "Store opening and morning cashier shift.", TemplateCategory.WorkTemplate,
                ["RETAIL"], ["SEVEN_DAY_OPS", "ROTATING_SHIFT"],
                new() { ["StartTime"] = "08:30", ["EndTime"] = "16:30", ["CrossesMidnight"] = "false", ["ShiftColor"] = "blue" },
                FeatureKeys.TimeAttendance),
            Make("WT_TRANSPORT_TRIP", "Trip & Marine Crew Duty", "Trip-based driver and vessel crew duty schedule.", TemplateCategory.DutyTemplate,
                ["TRANSPORT", "HOSPITALITY"], ["FIELD_OPERATIONS", "SEVEN_DAY_OPS"],
                new() { ["DutyType"] = "TripBased", ["AttendanceMode"] = "FieldOrMobile", ["ShiftColor"] = "teal" },
                FeatureKeys.TimeAttendance),
            Make("WT_PRAYER_SEGMENTS", "Prayer-Based Multi-Segment Duty", "Five daily prayer-time attendance segments for mosque staff.", TemplateCategory.DutyTemplate,
                ["RELIGIOUS"], ["SEVEN_DAY_OPS", "MIXED_MODEL"],
                new() { ["DutyType"] = "PrayerSegments", ["UsesDynamicPrayerTimetable"] = "true", ["SegmentsPerDay"] = "5" },
                FeatureKeys.TimeAttendance),

            // --- Rotation Templates ---
            Make("ROT_NURSING_8DAY", "Nursing 3-Shift Rotation (M-M-E-E-N-N-O-O)", "8-day continuous 3-shift clinical rotation with 2 off-duty days.", TemplateCategory.RotationTemplate,
                ["HEALTHCARE"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["CycleLengthDays"] = "8", ["Pattern"] = "M,M,E,E,N,N,O,O", ["DefaultAssignmentMode"] = "DraftRoster" },
                FeatureKeys.TimeAttendance),
            Make("ROT_SECURITY_4ON4OFF", "Security 4-On / 4-Off Rotation", "8-day 12-hour continuous coverage rotation.", TemplateCategory.RotationTemplate,
                ["SECURITY", "HEALTHCARE", "MANUFACTURING"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["CycleLengthDays"] = "8", ["Pattern"] = "D,D,N,N,O,O,O,O", ["DefaultAssignmentMode"] = "DraftRoster" },
                FeatureKeys.TimeAttendance),
            Make("ROT_WEEKLY_5ON2OFF", "Standard 5-Day Work Week", "7-day cycle with 5 working days and 2 rest days.", TemplateCategory.RotationTemplate,
                ["CORPORATE", "GOVERNMENT", "EDUCATION", "NGO", "GENERAL"], ["STANDARD_OFFICE"],
                new() { ["CycleLengthDays"] = "7", ["Pattern"] = "A,A,A,A,A,O,O", ["DefaultAssignmentMode"] = "AutoAssign" },
                FeatureKeys.TimeAttendance),

            // --- Attendance, IAM Roles, Workflows, Payroll & Leave Templates ---
            Make("ATT_CROSS_MIDNIGHT", "Cross-Midnight Attendance Policy", "Matches overnight clock-out punches to the shift start date with grace window.", TemplateCategory.AttendancePolicy,
                ["HEALTHCARE", "HOSPITALITY", "SECURITY", "MANUFACTURING"], ["CONTINUOUS_24X7", "ROTATING_SHIFT"],
                new() { ["GraceMinutes"] = "10", ["CrossMidnightRule"] = "AnchorToShiftStart", ["OvertimeApprovalRequired"] = "true" },
                FeatureKeys.TimeAttendance, requiresConfirmation: true),
            Make("ROLE_SHIFT_SUPERVISOR", "Shift & Duty Supervisor Role", "Organisation role template for department/unit shift supervisors.", TemplateCategory.RoleTemplate,
                ["HEALTHCARE", "HOSPITALITY", "SECURITY", "RETAIL", "GENERAL"], ["CONTINUOUS_24X7", "ROTATING_SHIFT", "STANDARD_OFFICE"],
                new() { ["RoleCode"] = "SHIFT_SUPERVISOR", ["Permissions"] = "employees.view,attendance.view,attendance.approve,leave.view,leave.approve", ["DefaultScope"] = "Department" }),
            Make("WF_SHIFT_AND_OT", "Shift Change & Overtime Approval Workflow", "Two-stage supervisor + HR/finance approval for shift swaps and overtime.", TemplateCategory.ApprovalWorkflow,
                ["HEALTHCARE", "HOSPITALITY", "CORPORATE", "GOVERNMENT", "RETAIL", "SECURITY", "GENERAL"], ["MIXED_MODEL", "CONTINUOUS_24X7", "STANDARD_OFFICE"],
                new() { ["Stage1"] = "DirectSupervisor", ["Stage2"] = "DepartmentHead", ["AppliesTo"] = "ShiftChange,Overtime,OnCall" }),
            Make("PAY_SHIFT_ALLOWANCE", "Night & On-Call Shift Allowance", "Configurable payroll earning component for overnight and standby shifts.", TemplateCategory.PayrollComponent,
                ["HEALTHCARE", "HOSPITALITY", "SECURITY", "MANUFACTURING", "CORPORATE"], ["CONTINUOUS_24X7", "ON_CALL_OPS"],
                new() { ["ComponentCode"] = "SHIFT_ALLOWANCE", ["Taxable"] = "true", ["CalculationBasis"] = "ConfirmedOrganisationPolicy" },
                FeatureKeys.PayrollProcessing, requiresConfirmation: true),
            Make("LV_STANDARD_ANNUAL", "Configurable Annual & Sick Leave Categories", "Starter leave categories requiring organisation confirmation of entitlement days.", TemplateCategory.LeaveCategory,
                ["CORPORATE", "HEALTHCARE", "HOSPITALITY", "GOVERNMENT", "EDUCATION", "RETAIL", "GENERAL"], ["STANDARD_OFFICE", "MIXED_MODEL"],
                new() { ["AnnualLeaveDays"] = "Configurable", ["SickLeaveDays"] = "Configurable", ["RequiresConfirmation"] = "true" },
                FeatureKeys.LeaveManagement, requiresConfirmation: true)
        ];
    }

    public static List<SolutionPackDto> BuildSolutionPacks()
    {
        var pid = 1L;
        SolutionPackDto Pack(string code, string name, string desc, string industry, int priority, string[] templateCodes, string packType = "PrimaryIndustry")
        {
            var id = pid++;
            var order = 1;
            return new SolutionPackDto
            {
                SolutionPackId = id,
                PackCode = code,
                PackName = name,
                Description = desc,
                PrimaryIndustryCode = industry,
                PackType = packType,
                CommercialPriority = priority,
                CurrentVersion = 1,
                Status = TemplateLifecycleStatus.Published,
                Items = templateCodes.Select(tc => new SolutionPackItemDto
                {
                    PackItemId = id * 100 + order,
                    GlobalTemplateCode = tc,
                    TemplateVersion = 1,
                    ExecutionOrder = order++,
                    IsRequired = tc.StartsWith("WT_") || tc.StartsWith("ROLE_"),
                    IsRecommended = true,
                    RequiresConfirmation = tc is "ATT_CROSS_MIDNIGHT" or "PAY_SHIFT_ALLOWANCE" or "LV_STANDARD_ANNUAL",
                    DefaultSelected = true,
                    Category = tc.StartsWith("WT_ONCALL") || tc.StartsWith("WT_TRANSPORT") || tc.StartsWith("WT_PRAYER") ? TemplateCategory.DutyTemplate
                        : tc.StartsWith("WT_") ? TemplateCategory.WorkTemplate
                        : tc.StartsWith("ROT_") ? TemplateCategory.RotationTemplate
                        : tc.StartsWith("ATT_") ? TemplateCategory.AttendancePolicy
                        : tc.StartsWith("ROLE_") ? TemplateCategory.RoleTemplate
                        : tc.StartsWith("WF_") ? TemplateCategory.ApprovalWorkflow
                        : tc.StartsWith("PAY_") ? TemplateCategory.PayrollComponent
                        : TemplateCategory.LeaveCategory
                }).ToList()
            };
        }

        return
        [
            Pack("CORPORATE_SOE", "Corporate & SOE Essentials", "Fixed, flexible, hybrid, remote, and SOE operational arrangements.", "CORPORATE", 1, ["WT_CORP_8H", "WT_ONCALL_DUTY", "ROT_WEEKLY_5ON2OFF", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "PAY_SHIFT_ALLOWANCE", "LV_STANDARD_ANNUAL"]),
            Pack("HOSPITALITY_OPERATIONS", "Hospitality & Resort Operations", "Split shifts, continuous resort coverage, marine excursions, and seasonal planning.", "HOSPITALITY", 2, ["WT_MORNING_SHIFT", "WT_EVENING_SHIFT", "WT_NIGHT_SHIFT", "WT_SPLIT_FB", "WT_TRANSPORT_TRIP", "ATT_CROSS_MIDNIGHT", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "PAY_SHIFT_ALLOWANCE", "LV_STANDARD_ANNUAL"]),
            Pack("GOVERNMENT_ESSENTIALS", "Government & Councils Essentials", "Official working hours, Ramadan arrangements, and public-sector workflows.", "GOVERNMENT", 3, ["WT_ADMIN_HOURS", "WT_GOV_RAMADAN", "ROT_WEEKLY_5ON2OFF", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "LV_STANDARD_ANNUAL"]),
            Pack("HEALTHCARE_ESSENTIALS", "Healthcare Essentials", "Clinical shifts, nursing rotations, long day/night, and on-call duties.", "HEALTHCARE", 4, ["WT_MORNING_SHIFT", "WT_EVENING_SHIFT", "WT_NIGHT_SHIFT", "WT_ADMIN_HOURS", "WT_LONG_DAY", "WT_LONG_NIGHT", "WT_ONCALL_DUTY", "ROT_NURSING_8DAY", "ATT_CROSS_MIDNIGHT", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "PAY_SHIFT_ALLOWANCE", "LV_STANDARD_ANNUAL"]),
            Pack("EDUCATION_ESSENTIALS", "Education Essentials", "Teaching sessions, academic duties, and administrative schedules.", "EDUCATION", 5, ["WT_EDU_TEACHING", "WT_ADMIN_HOURS", "ROT_WEEKLY_5ON2OFF", "ROLE_SHIFT_SUPERVISOR", "LV_STANDARD_ANNUAL"]),
            Pack("RETAIL_OPERATIONS", "Retail Operations", "Opening, evening, and split retail shifts with branch supervisor roles.", "RETAIL", 6, ["WT_RETAIL_OPENING", "WT_EVENING_SHIFT", "WT_SPLIT_FB", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "LV_STANDARD_ANNUAL"]),
            Pack("SECURITY_OPERATIONS", "Security Operations", "Overnight shifts, 12-hour long shifts, and 4-on/4-off continuous coverage.", "SECURITY", 7, ["WT_MORNING_SHIFT", "WT_NIGHT_SHIFT", "WT_LONG_DAY", "WT_LONG_NIGHT", "ROT_SECURITY_4ON4OFF", "ATT_CROSS_MIDNIGHT", "ROLE_SHIFT_SUPERVISOR", "PAY_SHIFT_ALLOWANCE"]),
            Pack("TRANSPORT_LOGISTICS", "Transport & Logistics", "Trip-based driver and vessel crew duty arrangements.", "TRANSPORT", 8, ["WT_TRANSPORT_TRIP", "WT_MORNING_SHIFT", "WT_NIGHT_SHIFT", "ATT_CROSS_MIDNIGHT", "ROLE_SHIFT_SUPERVISOR"]),
            Pack("NGO_FIELD", "NGO & Field Operations", "Standard office, project-based, and community field duty arrangements.", "NGO", 9, ["WT_CORP_8H", "WT_TRANSPORT_TRIP", "ROT_WEEKLY_5ON2OFF", "LV_STANDARD_ANNUAL"]),
            Pack("RELIGIOUS_SERVICES", "Religious Services", "Official working hours combined with dynamic prayer-based attendance segments.", "RELIGIOUS", 10, ["WT_ADMIN_HOURS", "WT_PRAYER_SEGMENTS", "ROLE_SHIFT_SUPERVISOR"]),
            Pack("MANUFACTURING_INDUSTRIAL", "Manufacturing & Industrial", "Continuous 3-shift production and emergency maintenance callout.", "MANUFACTURING", 11, ["WT_MORNING_SHIFT", "WT_EVENING_SHIFT", "WT_NIGHT_SHIFT", "WT_ONCALL_DUTY", "ROT_SECURITY_4ON4OFF", "ATT_CROSS_MIDNIGHT", "PAY_SHIFT_ALLOWANCE"]),
            Pack("EMERGENCY_ONCALL", "Emergency & On-Call Add-On", "Standby, callout, and emergency duty pack compatible with any primary industry.", "HEALTHCARE", 12, ["WT_ONCALL_DUTY", "ATT_CROSS_MIDNIGHT", "WF_SHIFT_AND_OT", "PAY_SHIFT_ALLOWANCE"], "OperatingModel"),
            Pack("GENERAL_ORG", "General Organisation Pack", "Neutral starter work hours, roles, and workflows for custom organisations.", "GENERAL", 13, ["WT_CORP_8H", "ROT_WEEKLY_5ON2OFF", "ROLE_SHIFT_SUPERVISOR", "WF_SHIFT_AND_OT", "LV_STANDARD_ANNUAL"])
        ];
    }

    public static string ComputeChecksum(Dictionary<string, string> settings)
    {
        var canonical = JsonSerializer.Serialize(settings.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(k => k.Key, v => v.Value));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}
