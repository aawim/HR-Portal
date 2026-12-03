using HRM.Api.Infrastructure;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using HRM.Models;
using HRM.Services;
using HRM.Services.Interfaces;
using HRM;


using HRM.Services.Repositories;
using HRM.Caching;
using HRM.WorkPlanning.Abstractions;
using HRM.WorkPlanning.Builders;
using HRM.WorkPlanning.Services;

using HRM.Services.WorkPlanning;
using HRM.Services.Attendance.Repositories;
using HRM.Services.Attendance.Abstraction;
using HRM.Services.Attendance.Abstraction.Services;
using HRM.WorkPlanning.Services.Schedules;
using HRM.WorkPlanning.Abstractions.Schedules;
using HRM.WorkPlanning.Abstractions.JobWorkTemplateAssignment;
using HRM.WorkPlanning.Services.JobWorkTemplateAssignmentService;
using HRM.Services.Interfaces.Profile;
using HRM.Services.Interfaces.Leave;
using HRM.Services.Leave;
using HRM.Services.JobLeaveTypes;
using HRM.Services.Interfaces.JobLeaveTypes;
using HRM.Services.JobPosition;
using HRM.Services.Interfaces.JobPosition;
using HRM.Services.Interfaces.LeaveType;

using HRM.Services.Attendance.AttendancePlan;
using HRM.WorkPlanning;
using HRM.Models.Archives;
using HRM.Services.Attendance.Evaluation;
using HRM.Services.Attendance;
using HRM.Services.Interfaces.AppovalWF;




namespace HRM.Api.Infrastructure;
public static class BackendServiceRegistration
{
    public static IServiceCollection AddHrmBackendServices(this IServiceCollection services, bool includeBackgroundWorkers = true)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, HRM.Api.Authentication.ApiAuthenticationStateProvider>();
        services.AddScoped<Microsoft.AspNetCore.Components.NavigationManager, HRM.Api.Authentication.ApiNavigationManager>();
        services.AddScoped<HRM.Application.Interfaces.Budget.IBudgetService, HRM.Services.BudgetService>();
        services.AddScoped<HRM.Services.BudgetService>();
        services.AddScoped<WorkingHoursSettingsService>();
        services.AddScoped<JobTypeOvertimeSettingsService>();
        services.AddScoped<ScopeScheduleSettingsService>();
        services.AddScoped<GroupsManagementService>();
        services.AddScoped<StaffGroupService>();
        services.AddScoped<SloganService>();
        services.AddScoped<LeaveConfigurationSettingsService>();
        services.AddScoped<IndividualRegistrationService>();
        services.AddScoped<OvertimeRequestService>();
        services.AddScoped<FormerStaffService>();
        services.AddScoped<WeeklyWorkingHoursService>();
        services.AddScoped<WeeklyHourExceptionService>();

        services.AddScoped<ISequenceNumberService, SequenceNumberService>();
        services.AddScoped<IRequestService, RequestService>();

        services.AddScoped<
            IAttendanceSegmentEvaluator,
            AttendanceSegmentEvaluator>();

        services.AddScoped<
            IAttendanceWorkPlanResolver,
            AttendanceWorkPlanResolver>();

        services.AddScoped<IWorkPlanGenerator, WorkPlanGenerator>();
        services.AddScoped<HRM.WorkPlanning.Services.DutyRosterService>();

        services.AddScoped<IJobWorkTemplateService, JobWorkTemplateService>();

        services.AddScoped<
            ILeaveTypeCatalogueService,
            LeaveTypeCatalogueService>();

        services.AddScoped<
            ILeavePolicyService,
            LeavePolicyService>();

        services.AddScoped<
            IAttendanceResolver,
            AttendanceResolver>();

        services.AddScoped<
            IAttendanceEvaluationService,
            AttendanceEvaluationService>();

        services.AddScoped<
            global::HRM.Services.Attendance.Reconciliation.IAttendanceReconciliationService,
            global::HRM.Services.Attendance.Reconciliation.AttendanceReconciliationService>();

        services.AddScoped<
            IWorkflowDefinitionService,
            WorkflowDefinitionService>();

        services.AddScoped<
            IWorkflowApproverResolver,
            WorkflowApproverResolver>();

        services.AddScoped<
            IWorkflowRequestContextResolver,
            WorkflowRequestContextResolver>();

        services.AddScoped<
            IWorkflowEngine,
            WorkflowEngine>();

        services.AddScoped<
            IWorkflowActorProvider,
            WorkflowActorProvider>();

        services.AddScoped<UserContext, UserContext>();

        services.AddScoped<IJobPosition, JobPositionService>();

        services.AddScoped<IProfileService, ProfileService>();

        services.AddScoped<IJobWorkTemplateAssignmentService,JobWorkTemplateAssignmentService>();

        services.AddScoped<IStaffScheduleService, StaffScheduleService>();

        services.AddScoped<IManualWorkAssignmentService,ManualWorkAssignmentService>();

        services.AddScoped<IManualWorkAssignmentLookupService,ManualWorkAssignmentLookupService>();

        services.AddScoped<IWorkPlanService, WorkPlanService>();

        services.AddScoped<IWorkTemplateService, WorkTemplateService>();

        services.AddScoped<IWorkTypeService, WorkTypeService>();

        services.AddScoped<IWorkAssignmentManagementService,WorkAssignmentManagementService>();

        services.AddScoped<IWorkAssignmentOwnershipService,WorkAssignmentOwnershipService>();

        services.AddScoped<IAttendanceDuplicateValidator,AttendanceDuplicateValidator>();

        services.AddScoped<IAttendanceLogProcessor,AttendanceLogProcessor>();

        services.AddScoped<IAttendancePlanService,AttendancePlanService>();

        services.AddScoped<IAttendanceLogResolutionRepository, AttendanceLogResolutionRepository>();

        services.AddScoped<IWorkAssignmentGenerator, WorkAssignmentGeneratorService>();

        services.AddScoped<IWorkAssignmentResolver,WorkAssignmentResolver>();

        services.AddScoped<IWorkPlanningService,WorkPlanningService>();

        services.AddScoped<IWorkPlanBuilder,WorkPlanBuilder>();

        services.AddScoped<IPlanningProviderResolver, PlanningProviderResolver>();
        services.AddScoped<IWorkforcePolicyResolver, WorkforcePolicyResolver>();
        services.AddScoped<IWorkforcePolicyManagementService, WorkforcePolicyManagementService>();
        services.AddScoped<IWorkforceConstraintService, WorkforceConstraintService>();
        services.AddScoped<IWorkforceRosterService, WorkforceRosterService>();
        services.AddScoped<IWorkforcePayrollExportService, WorkforcePayrollExportService>();
        services.AddScoped<IDutyOperationService, DutyOperationService>();
        services.AddHostedService<DutyOperationApprovalCompletionService>();
        services.AddScoped<IWorkTimeLedgerService, WorkTimeLedgerService>();
        services.AddScoped<IDutyAvailabilityService, DutyAvailabilityService>();
        services.AddScoped<IWorkforceAttendanceSessionService, WorkforceAttendanceSessionService>();
        services.AddScoped<IWorkforceScheduleReviewService, WorkforceScheduleReviewService>();

        services.AddScoped<IWorkPlanValidator, WorkPlanValidator>();

        services.AddScoped<HRM.Services.Leave.LeaveHandoverRuleSettingsService>();
        services.AddScoped<IJobLeaveTypeService, JobLeaveTypeService>();
        services.AddScoped<IEffectivePermissionService,EffectivePermissionService>();
        services.AddScoped<IUserContextBuilder, UserContextBuilder>();
        services.AddScoped<IUserAccessService, UserAccessService>();
        services.AddScoped<IIndividualRegistryService, IndividualRegistryService>();
        services.AddScoped<IWorkspaceDirectoryService, WorkspaceDirectoryService>();
        services.AddScoped<IMyAttendanceSupportService, MyAttendanceSupportService>();
        services.AddScoped<IAttendanceRequestResourceBuilder,AttendanceRequestResourceBuilder>();
        services.AddScoped<ILeaveResourceBuilder,LeaveResourceBuilder>();
        services.AddScoped<IIndividualResourceBuilder,IndividualResourceBuilder>();
        services.AddScoped<IBusinessAccessService,BusinessAccessService>();
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddScoped<UserService>();
        services.AddScoped<IUserService>(sp => sp.GetRequiredService<UserService>());
        services.AddScoped<UserPreferenceService>();
        services.AddScoped<StaffChatService>();
        services.AddScoped<WorkspaceRecentSearchService>();
        services.AddScoped<RequestNotificationService>();
        services.AddScoped<HRM.Services.Leave.LeaveAccrualSettingsService>();
        services.AddScoped<HRM.Services.Leave.LeaveCarryForwardService>();
        if (includeBackgroundWorkers) services.AddHostedService<HRM.Services.Leave.LeaveAccrualWorker>();
        services.AddMemoryCache();
        services.AddScoped<IUserContextCache, UserContextCache>();

        services.AddScoped<IJobService, JobService>();
        services.AddScoped<ToastService>();

        services.AddScoped<AttendanceLogService>();

        services.AddScoped<IOrganisationService, OrganisationService>();
        services.AddScoped<IOperationLogService, OperationLogService>();
        services.AddScoped<IStaffService, StaffService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<ILeaveService, LeaveService>();
        services.AddScoped<ILeaveReceiptService, LeaveReceiptService>();
        services.AddScoped<LeaveFlowConfigurationService>();
        services.AddScoped<RequestTransitionSettingsService>();
        services.AddScoped<HRM.Services.Leave.LeaveHandoverService>();
        services.AddScoped<HRM.Services.Leave.LeaveCalendarService>();
        services.AddScoped<HRM.Services.Calendar.OrganisationEventService>();
        services.AddScoped<HRM.Services.Communications.CommunicationHubService>();
        services.AddHttpClient<HRM.Communications.Infrastructure.TelegramCommunicationProvider>(client => client.BaseAddress = new Uri("https://api.telegram.org/")).RemoveAllLoggers();
        services.AddScoped<HRM.Communications.Contracts.ICommunicationConnectionValidator>(provider => provider.GetRequiredService<HRM.Communications.Infrastructure.TelegramCommunicationProvider>());
        services.AddScoped<HRM.Services.Contracts.CommunicationHubContracts.IOperations>(provider => provider.GetRequiredService<HRM.Services.Communications.CommunicationHubService>());
        services.AddScoped<HRM.Services.Calendar.Contracts.IOrganisationCalendarResolver, HRM.Services.Calendar.OrganisationCalendarResolver>();
        services.AddScoped<HRM.Services.Calendar.OrganisationCalendarService>();
        services.AddScoped<HRM.Services.Calendar.SupervisorCalendarService>();
        services.AddScoped<HRM.Services.Calendar.CalendarImpactService>();
        services.AddScoped<HRM.Services.OrganisationWorkspaceService>();
        services.AddScoped<IUserTodoService, UserTodoService>();
        services.AddScoped<ILeaveChangeService, HRM.Services.Leave.LeaveChangeService>();
        services.AddScoped<HRM.Services.JobTypeConfigurationService>();
        services.AddScoped<HRM.Services.StaffOnboardingService>();
        services.AddScoped<HRM.Services.PositionOverviewService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentRequisitionService, HRM.Services.RecruitmentRequisitionService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentApplicationService, HRM.Services.RecruitmentApplicationService>();
        services.AddScoped<HRM.Services.StaffPositionManagementService>();
        services.AddScoped<HRM.Services.PermissionSettingsService>();
        services.AddScoped<HRM.Services.UserSettingsService>();
        services.AddScoped<HRM.Services.AdminAccessGrantService>();
        services.AddScoped<HRM.Services.LateCheckInRequestService>();
        services.AddScoped<HRM.Services.OrganisationPermissionService>();
        services.AddScoped<HRM.Services.OrganisationResourceSettingsService>();
        services.AddScoped<HRM.Services.OrganisationSettingsService>();
        services.AddScoped<HRM.Services.SupervisorChangeRequestService>();
        services.AddScoped<HRM.Services.HrRequestInboxService>();
        services.AddScoped<HRM.Services.LeaveSetConfigurationService>();
        services.AddScoped<IStaffTransferActivationService, HRM.Services.StaffTransferActivationService>();
        services.AddScoped<HRM.Services.StaffTransferService>();
        services.AddScoped<HRM.Services.StaffSeparationService>();
        services.AddScoped<HRM.Services.StaffAssetService>();
        services.AddScoped<HRM.Api.Services.CertificateService>();
        services.AddScoped<HRM.Services.Contracts.CertificateServiceContracts.IOperations>(provider => provider.GetRequiredService<HRM.Api.Services.CertificateService>());
        services.AddScoped<IDocumentStorageProvider, HRM.Api.Services.PrivateSqlDocumentStorageProvider>();
        services.AddScoped<HRM.Api.Services.DocumentManagementService>();
        services.AddScoped<HRM.Services.Contracts.DocumentManagementServiceContracts.IOperations>(provider => provider.GetRequiredService<HRM.Api.Services.DocumentManagementService>());
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentOfficialTemplateService, HRM.Services.RecruitmentOfficialTemplateService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentScreeningService, HRM.Services.RecruitmentScreeningService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentAssessmentService, HRM.Services.RecruitmentAssessmentService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentResultService, HRM.Services.RecruitmentResultService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentOfferService, HRM.Services.RecruitmentOfferService>();
        services.AddScoped<HRM.Application.Contracts.Recruitment.IRecruitmentOnboardingHandoffService, HRM.Services.RecruitmentOnboardingHandoffService>();
        if (includeBackgroundWorkers) services.AddHostedService<HRM.Services.StaffTransferActivationWorker>();

        services.AddUserAppData();
        services.AddScoped<HRM.Application.Contracts.Pages.ILeaveApplications, HRM.Services.Transport.LeaveApplicationsService>();
        services.AddScoped<PortalContext>();
        services.AddScoped<UserRepository>();

        services.AddScoped<IUserContext, UserContext>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IAttendanceRequestService, AttendanceRequestService>();
        services.AddScoped<IJobDataLoader, JobDataLoader>();

        services.AddScoped<IAttendanceLogDataLoader, AttendanceLogDataLoader>();
        services.AddScoped<IGeographyService, GeographyService>();
        services.AddScoped<IIndividual, IndividualService>();
        services.AddScoped<IAddress, AddressService>();
        services.AddScoped<ITeam, TeamService>();

        // Payroll & Compensation Services
        services.AddSingleton<HRM.Application.Features.Payroll.IPayrollCalculationEngine, HRM.Application.Features.Payroll.PayrollCalculationEngine>();
        services.AddSingleton<HRM.Application.Features.Payroll.IPayComponentPeriodResolver, HRM.Application.Features.Payroll.PayComponentPeriodResolver>();
        services.AddSingleton<HRM.Application.Features.Payroll.IPayrollAdjustmentCalculator, HRM.Application.Features.Payroll.PayrollAdjustmentCalculator>();
        services.AddScoped<HRM.Application.Features.Payroll.IRemunerationHistoryService, HRM.Services.Payroll.RemunerationHistoryService>();
        services.AddScoped<HRM.Application.Features.Payroll.IRemunerationRevisionService, HRM.Services.Payroll.RemunerationRevisionService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollAdjustmentService, HRM.Services.Payroll.PayrollAdjustmentService>();
        services.AddScoped<HRM.Application.Features.Payroll.IManualPayrollAdjustmentService, HRM.Services.Payroll.ManualPayrollAdjustmentService>();
        services.AddScoped<HRM.Application.Features.Payroll.IRetroactivePayrollService, HRM.Services.Payroll.RetroactivePayrollService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollReconciliationService, HRM.Services.Payroll.PayrollReconciliationService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollQueueService, HRM.Services.Payroll.PayrollQueueService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollSnapshotService, HRM.Services.Payroll.PayrollSnapshotService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollProcessor, HRM.Services.Payroll.PayrollProcessor>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollApprovalService, HRM.Services.Payroll.PayrollApprovalService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayrollPaymentService, HRM.Services.Payroll.PayrollPaymentService>();
        services.AddScoped<HRM.Application.Features.Payroll.IPayslipService, HRM.Services.Payroll.PayslipService>();
        services.AddScoped<HRM.Application.Contracts.Pages.IEnterprisePayroll, HRM.Services.Payroll.EnterprisePayrollService>();

        // Attendance Deduction Service (Maldives Civil Service Regulation & Payroll Integration)
        services.AddScoped<HRM.Services.Attendance.Deductions.AttendanceDeductionService>();
        services.AddScoped<HRM.Services.Interfaces.IAttendanceDeductionService>(p => p.GetRequiredService<HRM.Services.Attendance.Deductions.AttendanceDeductionService>());
        if (includeBackgroundWorkers) services.AddHostedService<HRM.Services.Attendance.Deductions.AttendanceDeductionWorker>();
        if (includeBackgroundWorkers) services.AddHostedService<HRM.Services.TalentReminderWorker>();

        // Staff Goods Loan Management Services
        services.AddSingleton<HRM.Application.Features.GoodsLoans.IGoodsLoanScheduleCalculator, HRM.Application.Features.GoodsLoans.GoodsLoanScheduleCalculator>();
        services.AddScoped<HRM.Application.Contracts.Pages.IGoodsLoanService, HRM.Services.GoodsLoans.GoodsLoanService>();

        // Enterprise Audit Logging (HRM.AuditLogs) — TryAdd allows Program.cs AddAuditLogs(...) to take precedence
        services.AddOptions<HRM.AuditLogs.Options.AuditLogOptions>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.AuditLogs.Abstractions.IAuditClock, HRM.AuditLogs.Abstractions.SystemAuditClock>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.AuditLogs.Abstractions.IAuditContextAccessor, HrmAuditContextAccessor>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.AuditLogs.Abstractions.IAuditLogService, HRM.AuditLogs.Services.AuditLogService>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.AuditLogs.Abstractions.IAuditLogQueryService, HRM.AuditLogs.Services.AuditLogQueryService>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.AuditLogs.Interceptors.AuditSaveChangesInterceptor>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<IDbContextFactory<HRM.AuditLogs.Persistence.AuditDbContext>>(
            services,
            _ => new FallbackAuditDbContextFactory());

        // Enterprise Activity Logging (HRM.ActivityLogs) — TryAdd allows Program.cs AddActivityLogs(...) to take precedence
        services.AddOptions<HRM.ActivityLogs.Models.ActivityLogOptions>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.ActivityLogs.Abstractions.IActivityClock, HRM.ActivityLogs.Abstractions.SystemActivityClock>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.ActivityLogs.Abstractions.IActivityContextAccessor, HrmActivityContextAccessor>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.ActivityLogs.Processing.ActivityQueueChannel>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.ActivityLogs.Abstractions.IActivityLogService, HRM.ActivityLogs.Services.ActivityLogService>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<HRM.ActivityLogs.Abstractions.IActivityLogQueryService, HRM.ActivityLogs.Services.ActivityLogQueryService>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<IDbContextFactory<HRM.ActivityLogs.Persistence.ActivityDbContext>>(
            services,
            _ => new FallbackActivityDbContextFactory());

        services.AddHrmApiEndpoints();
        services.AddAuthorization();

        return services;
    }

    private sealed class FallbackActivityDbContextFactory : IDbContextFactory<HRM.ActivityLogs.Persistence.ActivityDbContext>
    {
        public HRM.ActivityLogs.Persistence.ActivityDbContext CreateDbContext()
            => throw new InvalidOperationException("ActivityDbContext connection string is not configured. Call services.AddActivityLogs(configuration).");
    }
    private sealed class FallbackAuditDbContextFactory : IDbContextFactory<HRM.AuditLogs.Persistence.AuditDbContext>
    {
        public HRM.AuditLogs.Persistence.AuditDbContext CreateDbContext()
            => throw new InvalidOperationException("AuditDbContext connection string is not configured. Call services.AddAuditLogs(configuration).");
    }
}
