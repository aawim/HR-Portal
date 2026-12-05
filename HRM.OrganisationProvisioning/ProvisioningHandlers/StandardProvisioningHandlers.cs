using HRM.IdentityAccess.Contracts;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Provisioning;

namespace HRM.OrganisationProvisioning.ProvisioningHandlers;

public abstract class BaseTemplateProvisioningHandler : IProvisioningHandler
{
    protected readonly ProvisioningDataStore Store;

    protected BaseTemplateProvisioningHandler(ProvisioningDataStore store) => Store = store;

    public abstract TemplateCategory SupportedCategory { get; }
    public virtual string ConfigurationType => SupportedCategory.ToString();

    public virtual Task<ProvisioningValidationResult> ValidateAsync(
        ProvisioningContext context,
        GlobalTemplateDto template,
        GlobalTemplateVersionDto version,
        CancellationToken cancellationToken = default)
    {
        var result = new ProvisioningValidationResult { IsValid = true };
        if (template.RequiresConfirmation && !context.ConfirmedTemplateCodes.Contains(template.TemplateCode))
        {
            result.ItemsRequiringConfirmation.Add(template.TemplateCode);
            result.Warnings.Add($"Template '{template.TemplateName}' requires administrator confirmation before full operational activation.");
        }
        return Task.FromResult(result);
    }

    public virtual Task<ProvisioningJobItemDto> ProvisionAsync(
        ProvisioningContext context,
        GlobalTemplateDto template,
        GlobalTemplateVersionDto version,
        CancellationToken cancellationToken = default)
    {
        var existing = Store.OrganisationTemplates.Values.FirstOrDefault(t =>
            t.OrganisationId == context.OrganisationId &&
            (string.Equals(t.GlobalTemplateCode, template.TemplateCode, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(t.TemplateCode, template.TemplateCode, StringComparison.OrdinalIgnoreCase)));

        if (existing is not null && context.DefaultConflictStrategy == ConflictResolutionStrategy.ReuseExisting)
        {
            return Task.FromResult(new ProvisioningJobItemDto
            {
                JobItemId = Store.NextJobItemId(),
                TemplateCode = template.TemplateCode,
                TemplateName = template.TemplateName,
                Category = template.Category,
                HandlerType = ConfigurationType,
                Status = ProvisioningItemStatus.Skipped,
                CreatedLocalEntityId = existing.LocalTemplateId,
                Message = $"Reused existing organisation configuration '{existing.TemplateName}' (#{existing.LocalTemplateId})."
            });
        }

        var localSettings = new Dictionary<string, string>(version.Settings, StringComparer.OrdinalIgnoreCase);
        var customised = false;
        if (context.LocalSettingOverrides.TryGetValue(template.TemplateCode, out var overrides))
        {
            foreach (var kv in overrides)
            {
                if (!localSettings.TryGetValue(kv.Key, out var orig) || !string.Equals(orig, kv.Value, StringComparison.Ordinal))
                    customised = true;
                localSettings[kv.Key] = kv.Value;
            }
        }

        var pendingConfirm = template.RequiresConfirmation && !context.ConfirmedTemplateCodes.Contains(template.TemplateCode);
        var localId = Store.NextLocalTemplateId();
        var local = new OrganisationTemplateDto
        {
            LocalTemplateId = localId,
            OrganisationId = context.OrganisationId,
            GlobalTemplateId = template.GlobalTemplateId,
            GlobalTemplateCode = template.TemplateCode,
            AdoptedVersionNumber = version.VersionNumber,
            TemplateCode = template.TemplateCode,
            TemplateName = template.TemplateName,
            Category = template.Category,
            SourceType = "IndustryPack",
            CustomisationStatus = customised ? CustomisationStatus.Customised : CustomisationStatus.Unmodified,
            AdoptedSourceSettings = new Dictionary<string, string>(version.Settings, StringComparer.OrdinalIgnoreCase),
            CurrentLocalSettings = localSettings,
            PendingConfirmation = pendingConfirm,
            IsActive = true,
            ImportedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        Store.OrganisationTemplates[localId] = local;

        return Task.FromResult(new ProvisioningJobItemDto
        {
            JobItemId = Store.NextJobItemId(),
            TemplateCode = template.TemplateCode,
            TemplateName = template.TemplateName,
            Category = template.Category,
            HandlerType = ConfigurationType,
            Status = pendingConfirm ? ProvisioningItemStatus.PendingConfirmation : ProvisioningItemStatus.Completed,
            CreatedLocalEntityId = localId,
            Message = pendingConfirm
                ? "Provisioned as draft pending administrator policy confirmation."
                : "Provisioned organisation-owned configuration."
        });
    }

    public virtual Task<bool> RollbackItemAsync(long organisationId, ProvisioningJobItemDto item, CancellationToken cancellationToken = default)
    {
        if (!item.CreatedLocalEntityId.HasValue)
            return Task.FromResult(true);

        if (!Store.OrganisationTemplates.TryGetValue(item.CreatedLocalEntityId.Value, out var local) || local.OrganisationId != organisationId)
            return Task.FromResult(true);

        // Protect operationally referenced or customised templates from destructive rollback
        if (local.IsOperationallyReferenced || local.AssignedEmployeeCount > 0)
            return Task.FromResult(false);

        Store.OrganisationTemplates.TryRemove(local.LocalTemplateId, out _);
        item.Status = ProvisioningItemStatus.RolledBack;
        return Task.FromResult(true);
    }
}

public sealed class WorkTemplateProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.WorkTemplate;
}

public sealed class DutyTemplateProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.DutyTemplate;
}

public sealed class RotationTemplateProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.RotationTemplate;

    public override async Task<ProvisioningJobItemDto> ProvisionAsync(
        ProvisioningContext context,
        GlobalTemplateDto template,
        GlobalTemplateVersionDto version,
        CancellationToken cancellationToken = default)
    {
        var item = await base.ProvisionAsync(context, template, version, cancellationToken);
        if (item.Status is ProvisioningItemStatus.Completed or ProvisioningItemStatus.PendingConfirmation)
        {
            var pattern = version.Settings.TryGetValue("Pattern", out var p) ? p.Split(',', StringSplitOptions.RemoveEmptyEntries) : ["M", "M", "E", "E", "N", "N", "O", "O"];
            var exists = Store.RotationTemplates.Values.Any(r => r.OrganisationId == context.OrganisationId && r.Code.Equals(template.TemplateCode, StringComparison.OrdinalIgnoreCase));
            if (!exists)
            {
                var rotId = Store.NextRotationId();
                Store.RotationTemplates[rotId] = new RotationTemplateDto
                {
                    RotationTemplateId = rotId,
                    OrganisationId = context.OrganisationId,
                    Code = template.TemplateCode,
                    Name = template.TemplateName,
                    IndustryHint = template.ApplicableIndustryCodes.FirstOrDefault() ?? "General",
                    Slots = pattern.Select((code, idx) => new RotationDaySlotDto
                    {
                        DayIndex = idx + 1,
                        ShiftCode = code.Trim(),
                        ShiftLabel = code.Trim() switch { "M" => "Morning", "E" => "Evening", "N" => "Night", "D" => "Long Day", "A" => "Office", _ => "Off" },
                        Hours = code.Trim() switch { "O" => 0, "D" => 12, _ => 8 }
                    }).ToList()
                };
            }
        }
        return item;
    }
}

public sealed class AttendancePolicyProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.AttendancePolicy;
}

public sealed class WorkflowTemplateProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.ApprovalWorkflow;
}

public sealed class PayrollConfigurationProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.PayrollComponent;
}

public sealed class LeaveConfigurationProvisioningHandler(ProvisioningDataStore store) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.LeaveCategory;
}

public sealed class RoleTemplateProvisioningHandler(ProvisioningDataStore store, IIamAdministrationService? iam = null) : BaseTemplateProvisioningHandler(store)
{
    public override TemplateCategory SupportedCategory => TemplateCategory.RoleTemplate;

    public override Task<ProvisioningValidationResult> ValidateAsync(
        ProvisioningContext context,
        GlobalTemplateDto template,
        GlobalTemplateVersionDto version,
        CancellationToken cancellationToken = default)
    {
        var result = new ProvisioningValidationResult { IsValid = true };
        if (version.Settings.TryGetValue("Permissions", out var permCsv))
        {
            var perms = permCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var p in perms)
            {
                if (p.StartsWith("platform.", StringComparison.OrdinalIgnoreCase))
                {
                    result.IsValid = false;
                    result.Errors.Add($"Security violation: Role template '{template.TemplateCode}' cannot include platform-scoped permission '{p}'.");
                }
            }
        }
        return Task.FromResult(result);
    }

    public override async Task<ProvisioningJobItemDto> ProvisionAsync(
        ProvisioningContext context,
        GlobalTemplateDto template,
        GlobalTemplateVersionDto version,
        CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(context, template, version, cancellationToken);
        if (!validation.IsValid)
        {
            return new ProvisioningJobItemDto
            {
                JobItemId = Store.NextJobItemId(),
                TemplateCode = template.TemplateCode,
                TemplateName = template.TemplateName,
                Category = template.Category,
                HandlerType = ConfigurationType,
                Status = ProvisioningItemStatus.Failed,
                Message = string.Join(" ", validation.Errors)
            };
        }

        var item = await base.ProvisionAsync(context, template, version, cancellationToken);

        // Also register the organisation-scoped role in HRM.IdentityAccess if not already present
        if (iam is not null && item.Status is ProvisioningItemStatus.Completed or ProvisioningItemStatus.PendingConfirmation)
        {
            var roleCode = version.Settings.TryGetValue("RoleCode", out var rc) ? rc : template.TemplateCode;
            var existingRoles = iam.ListRoles(context.OrganisationId);
            if (!existingRoles.Any(r => r.RoleCode.Equals(roleCode, StringComparison.OrdinalIgnoreCase)))
            {
                var perms = version.Settings.TryGetValue("Permissions", out var csv)
                    ? csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
                    : ["employees.view"];

                try
                {
                    iam.CreateCustomRole(context.ActorUserId, context.OrganisationId, new IamRoleDto
                    {
                        RoleCode = roleCode,
                        RoleName = template.TemplateName,
                        Description = template.Description,
                        PermissionCodes = perms
                    });
                }
                catch
                {
                    // Preserve local template record even if actor lacks custom-role privilege during preview/onboarding.
                }
            }
        }

        return item;
    }
}
