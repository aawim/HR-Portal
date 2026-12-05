using HRM.Services.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using HRM.Models;
namespace HRM.Api.Infrastructure;

public sealed class ApiSessionFilter(IUserAccessService access) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedObjectResult(new ProblemDetails { Status = 401, Title = "Please sign in again." });
            return;
        }
        // MVC requests in the temporary Blazor host need their own scoped authentication state.
        // The principal is already verified by cookie authentication; circuit scopes are untouched.
        if (context.HttpContext.RequestServices.GetService<AuthenticationStateProvider>() is IHostEnvironmentAuthenticationStateProvider hostState)
            hostState.SetAuthenticationState(Task.FromResult(new AuthenticationState(context.HttpContext.User)));
        var action = context.ActionDescriptor as ControllerActionDescriptor;
        var allowsMissingEmployee = context.Controller.GetType().IsDefined(typeof(AllowMissingEmployeeAttribute), true) ||
            action?.MethodInfo.IsDefined(typeof(AllowMissingEmployeeAttribute), true) == true;
        if (!allowsMissingEmployee && await access.GetContextAsync() is not { UserId: > 0 })
        {
            context.Result = new UnauthorizedObjectResult(new ProblemDetails { Status = 401, Title = "Your employee session is unavailable. Please sign in again." });
            return;
        }
        var requirement = action?.MethodInfo.GetCustomAttribute<ApiPermissionAttribute>() ?? context.Controller.GetType().GetCustomAttribute<ApiPermissionAttribute>();
        if (!allowsMissingEmployee && context.HttpContext.RequestServices.GetService<IDbContextFactory<HrmTeContext>>() is { } factory)
        {
            var actor = await access.GetContextAsync();
            if (actor?.UserOrganisationId is int userOrg)
            {
                await using var db = await factory.CreateDbContextAsync(context.HttpContext.RequestAborted);
                if (db.Model.FindEntityType(typeof(TenantOnboardingFlow)) is not null)
                {
                    var orgId = await db.UserOrganisations.Where(x => x.UserOrganisationID == userOrg).Select(x => x.BusinessEntityID).SingleOrDefaultAsync();
                    var onboarding = await db.Set<TenantOnboardingFlow>().AsNoTracking().SingleOrDefaultAsync(x => x.OrganisationId == orgId);
                    if (onboarding is not null && (onboarding.Status != "Activated" || onboarding.SetupCompletedAtUtc is null && onboarding.AdministratorUserId != actor.UserId))
                    {
                        context.Result = new ObjectResult(new ProblemDetails { Status = 403, Title = "Your organisation administrator must complete tenant setup before other staff can access this workspace." }) { StatusCode = 403 };
                        return;
                    }
                }
            }
        }
        if (requirement is not null)
        {
            var actor = await access.GetContextAsync();
            // Attribute flags describe the actor; they are not permission grants. Treating HR
            // status as a blanket bypass would defeat separation of duties for payroll and
            // security administration. Only platform administration bypasses an explicit key.
            var allowed = actor?.IsSuperAdministrator == true;

            if (!allowed && actor?.IsSupervisor == true && requirement.Keys.Any(k => k is "Employee.View" or "Staff.Details" or "Attendance.View" or "Leave.View" or "Individual.View"))
            {
                allowed = true;
            }

            foreach (var permission in requirement.Keys) allowed |= await access.HasPermissionAsync(permission);
            if (!allowed)
            {
                context.Result = new ObjectResult(new ProblemDetails { Status = 403, Title = "You do not have permission to access this resource." }) { StatusCode = 403 };
                return;
            }
        }
        context.HttpContext.RequestAborted.ThrowIfCancellationRequested();
        await next();
    }
}
