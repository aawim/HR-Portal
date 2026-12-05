using HRM.Application.Interfaces.SaaS;
using HRM.IdentityAccess.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Contracts.Interfaces;
using HRM.OrganisationProvisioning.Industries;

namespace HRM.OrganisationProvisioning.Provisioning;

public sealed class OrganisationProvisioningService : IOrganisationProvisioningService
{
    private readonly ProvisioningDataStore _store;
    private readonly IReadOnlyDictionary<TemplateCategory, IProvisioningHandler> _handlers;
    private readonly IIamAdministrationService? _iam;
    private readonly IFeatureEntitlementService? _entitlements;

    public OrganisationProvisioningService(
        ProvisioningDataStore store,
        IEnumerable<IProvisioningHandler> handlers,
        IIamAdministrationService? iam = null,
        IFeatureEntitlementService? entitlements = null)
    {
        _store = store;
        _handlers = handlers.ToDictionary(h => h.SupportedCategory);
        _iam = iam;
        _entitlements = entitlements;
    }

    // -------------------------------------------------------------------------
    // Platform Administration: Industries, Operating Models, Templates, Packs
    // -------------------------------------------------------------------------
    public IReadOnlyList<IndustryDto> ListIndustries() =>
        _store.Industries.Values.OrderBy(i => i.ParentIndustryId ?? 0).ThenBy(i => i.IndustryId).ToList();

    public IndustryDto UpsertIndustry(long actorUserId, IndustryDto industry)
    {
        RequirePlatformAdmin(actorUserId, "UpsertIndustry");
        if (industry.IndustryId <= 0)
            industry.IndustryId = _store.NextIndustryId();
        _store.Industries[industry.IndustryId] = industry;
        return industry;
    }

    public IReadOnlyList<OperatingModelDto> ListOperatingModels() =>
        _store.OperatingModels.Values.OrderBy(m => m.Name).ToList();

    public IReadOnlyList<GlobalTemplateDto> ListGlobalTemplates(TemplateCategory? category = null, string? industryCode = null, string? search = null)
    {
        var query = _store.GlobalTemplates.Values.AsEnumerable();
        if (category.HasValue)
            query = query.Where(t => t.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(industryCode))
            query = query.Where(t => t.ApplicableIndustryCodes.Contains(industryCode, StringComparer.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(t => t.TemplateName.Contains(search, StringComparison.OrdinalIgnoreCase) || t.TemplateCode.Contains(search, StringComparison.OrdinalIgnoreCase) || t.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
        return query.OrderBy(t => t.Category).ThenBy(t => t.TemplateName).ToList();
    }

    public GlobalTemplateDto CreateGlobalTemplate(long actorUserId, GlobalTemplateDto template, Dictionary<string, string> initialSettings)
    {
        RequirePlatformAdmin(actorUserId, "CreateGlobalTemplate");
        ValidateNoUnsafePayload(initialSettings);

        template.GlobalTemplateId = _store.NextGlobalTemplateId();
        template.CurrentPublishedVersion = 0;
        template.Versions =
        [
            new GlobalTemplateVersionDto
            {
                VersionId = template.GlobalTemplateId * 100 + 1,
                GlobalTemplateId = template.GlobalTemplateId,
                VersionNumber = 1,
                Status = TemplateLifecycleStatus.Draft,
                ReleaseNotes = "Initial draft.",
                Settings = new Dictionary<string, string>(initialSettings, StringComparer.OrdinalIgnoreCase),
                ContentChecksum = ProvisioningSeedCatalogue.ComputeChecksum(initialSettings),
                CreatedAtUtc = DateTime.UtcNow
            }
        ];
        _store.GlobalTemplates[template.GlobalTemplateId] = template;
        return template;
    }

    public GlobalTemplateVersionDto CreateNewGlobalTemplateDraftVersion(long actorUserId, long globalTemplateId, Dictionary<string, string> updatedSettings, string releaseNotes)
    {
        RequirePlatformAdmin(actorUserId, "CreateGlobalTemplateVersion");
        ValidateNoUnsafePayload(updatedSettings);

        if (!_store.GlobalTemplates.TryGetValue(globalTemplateId, out var template))
            throw new KeyNotFoundException("Global template not found.");

        var nextVersion = (template.Versions.Count == 0 ? 0 : template.Versions.Max(v => v.VersionNumber)) + 1;
        var draft = new GlobalTemplateVersionDto
        {
            VersionId = globalTemplateId * 100 + nextVersion,
            GlobalTemplateId = globalTemplateId,
            VersionNumber = nextVersion,
            Status = TemplateLifecycleStatus.Draft,
            ReleaseNotes = releaseNotes,
            Settings = new Dictionary<string, string>(updatedSettings, StringComparer.OrdinalIgnoreCase),
            ContentChecksum = ProvisioningSeedCatalogue.ComputeChecksum(updatedSettings),
            CreatedAtUtc = DateTime.UtcNow
        };
        template.Versions.Add(draft);
        return draft;
    }

    public GlobalTemplateVersionDto PublishGlobalTemplateVersion(long actorUserId, long globalTemplateId, int versionNumber)
    {
        RequirePlatformAdmin(actorUserId, "PublishGlobalTemplateVersion");

        if (!_store.GlobalTemplates.TryGetValue(globalTemplateId, out var template))
            throw new KeyNotFoundException("Global template not found.");

        var version = template.Versions.FirstOrDefault(v => v.VersionNumber == versionNumber)
                      ?? throw new KeyNotFoundException($"Version {versionNumber} not found.");

        if (version.Status == TemplateLifecycleStatus.Published)
            throw new InvalidOperationException("Published global template versions are immutable and cannot be re-published or edited directly.");

        foreach (var prev in template.Versions.Where(v => v.Status == TemplateLifecycleStatus.Published))
            prev.Status = TemplateLifecycleStatus.Superseded;

        version.Status = TemplateLifecycleStatus.Published;
        version.PublishedAtUtc = DateTime.UtcNow;
        template.CurrentPublishedVersion = version.VersionNumber;

        // Mark adopting organisations as UpdateAvailable WITHOUT silently altering their local configurations!
        foreach (var local in _store.OrganisationTemplates.Values.Where(l => l.GlobalTemplateId == globalTemplateId))
        {
            if (local.AdoptedVersionNumber < version.VersionNumber)
                local.CustomisationStatus = CustomisationStatus.UpdateAvailable;
        }

        return version;
    }

    public IReadOnlyList<SolutionPackDto> ListSolutionPacks(string? industryCode = null)
    {
        var query = _store.SolutionPacks.Values.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(industryCode))
            query = query.Where(p => p.PrimaryIndustryCode.Equals(industryCode, StringComparison.OrdinalIgnoreCase) || p.PackType == "OperatingModel");
        return query.OrderBy(p => p.CommercialPriority).ThenBy(p => p.PackName).ToList();
    }

    public SolutionPackDto SaveSolutionPack(long actorUserId, SolutionPackDto pack)
    {
        RequirePlatformAdmin(actorUserId, "SaveSolutionPack");
        if (pack.SolutionPackId <= 0)
            pack.SolutionPackId = _store.NextPackId();
        _store.SolutionPacks[pack.SolutionPackId] = pack;
        return pack;
    }

    public ProvisioningValidationResult ValidateSolutionPack(long solutionPackId)
    {
        var result = new ProvisioningValidationResult { IsValid = true };
        if (!_store.SolutionPacks.TryGetValue(solutionPackId, out var pack))
        {
            result.IsValid = false;
            result.Errors.Add("Solution pack not found.");
            return result;
        }

        var itemCodes = new HashSet<string>(pack.Items.Select(i => i.GlobalTemplateCode), StringComparer.OrdinalIgnoreCase);
        foreach (var item in pack.Items)
        {
            var tpl = _store.FindGlobalTemplateByCode(item.GlobalTemplateCode);
            if (tpl is null)
            {
                result.IsValid = false;
                result.Errors.Add($"Missing global template '{item.GlobalTemplateCode}'.");
                continue;
            }

            var ver = tpl.Versions.FirstOrDefault(v => v.VersionNumber == item.TemplateVersion)
                      ?? tpl.Versions.FirstOrDefault(v => v.Status == TemplateLifecycleStatus.Published);
            if (ver is null)
            {
                result.IsValid = false;
                result.Errors.Add($"Template '{item.GlobalTemplateCode}' has no published version.");
                continue;
            }

            foreach (var dep in ver.DependencyTemplateCodes)
            {
                if (!itemCodes.Contains(dep) && _store.FindGlobalTemplateByCode(dep) is null)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Unresolved dependency '{dep}' required by '{item.GlobalTemplateCode}'.");
                }
            }
        }

        return result;
    }

    public SolutionPackDto PublishSolutionPack(long actorUserId, long solutionPackId)
    {
        RequirePlatformAdmin(actorUserId, "PublishSolutionPack");
        var validation = ValidateSolutionPack(solutionPackId);
        if (!validation.IsValid)
            throw new InvalidOperationException($"Cannot publish invalid solution pack: {string.Join("; ", validation.Errors)}");

        var pack = _store.SolutionPacks[solutionPackId];
        pack.Status = TemplateLifecycleStatus.Published;
        return pack;
    }

    // -------------------------------------------------------------------------
    // Provisioning Engine: Preview, Idempotent Execute, Retry, Safe Rollback
    // -------------------------------------------------------------------------
    public async Task<ProvisioningPreviewResult> PreviewProvisioningAsync(ProvisioningContext context, CancellationToken cancellationToken = default)
    {
        var resolved = ResolveDeduplicatedTemplates(context);
        var preview = new ProvisioningPreviewResult
        {
            OrganisationId = context.OrganisationId,
            ResolvedPackCodes = [.. context.PackCodes.Distinct(StringComparer.OrdinalIgnoreCase)],
            DeduplicatedTemplateCount = resolved.Count
        };

        foreach (var (tpl, ver) in resolved)
        {
            var catKey = tpl.Category.ToString();
            preview.CountsByCategory[catKey] = preview.CountsByCategory.GetValueOrDefault(catKey) + 1;

            if (!await IsFeatureEntitledAsync(context.OrganisationId, tpl.RequiredFeatureKey, cancellationToken))
            {
                preview.SkippedUnlicensedCodes.Add(tpl.TemplateCode);
                preview.Validation.SkippedUnlicensedItems.Add(tpl.TemplateCode);
                continue;
            }

            var existsLocally = _store.OrganisationTemplates.Values.Any(l =>
                l.OrganisationId == context.OrganisationId &&
                string.Equals(l.TemplateCode, tpl.TemplateCode, StringComparison.OrdinalIgnoreCase));

            if (existsLocally)
            {
                preview.ReusedTemplateCodes.Add(tpl.TemplateCode);
                preview.Validation.Conflicts.Add(new ProvisioningConflictDto
                {
                    TemplateCode = tpl.TemplateCode,
                    ConflictType = "DuplicateCode",
                    Description = $"Organisation already has '{tpl.TemplateName}'. Will reuse existing configuration.",
                    SuggestedResolution = ConflictResolutionStrategy.ReuseExisting
                });
            }
            else
            {
                preview.NewTemplateCodes.Add(tpl.TemplateCode);
            }

            if (tpl.RequiresConfirmation && !context.ConfirmedTemplateCodes.Contains(tpl.TemplateCode))
            {
                preview.ConfirmationRequiredCodes.Add(tpl.TemplateCode);
                preview.Validation.ItemsRequiringConfirmation.Add(tpl.TemplateCode);
            }

            if (_handlers.TryGetValue(tpl.Category, out var handler))
            {
                var hVal = await handler.ValidateAsync(context, tpl, ver, cancellationToken);
                if (!hVal.IsValid)
                {
                    preview.Validation.IsValid = false;
                    preview.Validation.Errors.AddRange(hVal.Errors);
                }
                preview.Validation.Warnings.AddRange(hVal.Warnings);
            }
        }

        return preview;
    }

    public async Task<ProvisioningJobDto> ExecuteProvisioningAsync(ProvisioningContext context, CancellationToken cancellationToken = default)
    {
        // Idempotency check: return existing job if the same IdempotencyKey was already executed for this organisation
        var existingJob = _store.ProvisioningJobs.Values.FirstOrDefault(j =>
            j.OrganisationId == context.OrganisationId &&
            string.Equals(j.IdempotencyKey, context.IdempotencyKey, StringComparison.Ordinal));
        if (existingJob is not null)
            return existingJob;

        var resolved = ResolveDeduplicatedTemplates(context);
        var job = new ProvisioningJobDto
        {
            JobId = _store.NextJobId(),
            OrganisationId = context.OrganisationId,
            IdempotencyKey = context.IdempotencyKey,
            PackCodes = [.. context.PackCodes.Distinct(StringComparer.OrdinalIgnoreCase)],
            RequestedByUserId = context.ActorUserId,
            RequestedAtUtc = DateTime.UtcNow,
            Status = ProvisioningJobStatus.Provisioning,
            TotalItems = resolved.Count
        };

        foreach (var (tpl, ver) in resolved)
        {
            if (!await IsFeatureEntitledAsync(context.OrganisationId, tpl.RequiredFeatureKey, cancellationToken))
            {
                job.Items.Add(new ProvisioningJobItemDto
                {
                    JobItemId = _store.NextJobItemId(),
                    TemplateCode = tpl.TemplateCode,
                    TemplateName = tpl.TemplateName,
                    Category = tpl.Category,
                    HandlerType = tpl.Category.ToString(),
                    Status = ProvisioningItemStatus.Skipped,
                    Message = $"Skipped: subscription entitlement '{tpl.RequiredFeatureKey}' is not active for this organisation."
                });
                job.SkippedItems++;
                continue;
            }

            if (!_handlers.TryGetValue(tpl.Category, out var handler))
            {
                job.Items.Add(new ProvisioningJobItemDto
                {
                    JobItemId = _store.NextJobItemId(),
                    TemplateCode = tpl.TemplateCode,
                    TemplateName = tpl.TemplateName,
                    Category = tpl.Category,
                    HandlerType = "Unregistered",
                    Status = ProvisioningItemStatus.Skipped,
                    Message = "No operational handler registered for category."
                });
                job.SkippedItems++;
                continue;
            }

            var itemResult = await handler.ProvisionAsync(context, tpl, ver, cancellationToken);
            job.Items.Add(itemResult);

            switch (itemResult.Status)
            {
                case ProvisioningItemStatus.Completed: job.CompletedItems++; break;
                case ProvisioningItemStatus.PendingConfirmation: job.PendingConfirmationItems++; break;
                case ProvisioningItemStatus.Skipped: job.SkippedItems++; break;
                case ProvisioningItemStatus.Failed: job.FailedItems++; break;
            }
        }

        job.CompletedAtUtc = DateTime.UtcNow;
        job.Status = job.FailedItems > 0
            ? (job.CompletedItems > 0 ? ProvisioningJobStatus.PartiallyProvisioned : ProvisioningJobStatus.ProvisioningFailed)
            : (job.PendingConfirmationItems > 0 ? ProvisioningJobStatus.PendingPolicyConfirmation : ProvisioningJobStatus.Ready);

        _store.ProvisioningJobs[job.JobId] = job;

        var adoptedSet = _store.OrganisationAdoptedPacks.GetOrAdd(context.OrganisationId.ToString(), _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        foreach (var pc in job.PackCodes)
            adoptedSet.Add(pc);

        return job;
    }

    public ProvisioningJobDto? GetProvisioningJob(long organisationId, long jobId) =>
        _store.ProvisioningJobs.TryGetValue(jobId, out var job) && job.OrganisationId == organisationId ? job : null;

    public IReadOnlyList<ProvisioningJobDto> ListProvisioningJobs(long? organisationId = null) =>
        _store.ProvisioningJobs.Values
            .Where(j => !organisationId.HasValue || j.OrganisationId == organisationId.Value)
            .OrderByDescending(j => j.RequestedAtUtc)
            .ToList();

    public async Task<ProvisioningJobDto> RetryFailedItemsAsync(long actorUserId, long organisationId, long jobId, CancellationToken cancellationToken = default)
    {
        if (!_store.ProvisioningJobs.TryGetValue(jobId, out var job) || job.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Provisioning job does not belong to this organisation.");

        var retryCtx = new ProvisioningContext { OrganisationId = organisationId, ActorUserId = actorUserId, PackCodes = job.PackCodes };
        foreach (var failed in job.Items.Where(i => i.Status == ProvisioningItemStatus.Failed).ToList())
        {
            var tpl = _store.FindGlobalTemplateByCode(failed.TemplateCode);
            var ver = tpl?.Versions.FirstOrDefault(v => v.Status == TemplateLifecycleStatus.Published);
            if (tpl is null || ver is null || !_handlers.TryGetValue(tpl.Category, out var handler)) continue;

            var retried = await handler.ProvisionAsync(retryCtx, tpl, ver, cancellationToken);
            failed.Status = retried.Status;
            failed.CreatedLocalEntityId = retried.CreatedLocalEntityId;
            failed.Message = retried.Message;
        }

        job.FailedItems = job.Items.Count(i => i.Status == ProvisioningItemStatus.Failed);
        job.CompletedItems = job.Items.Count(i => i.Status == ProvisioningItemStatus.Completed);
        job.Status = job.FailedItems == 0 ? ProvisioningJobStatus.Ready : ProvisioningJobStatus.PartiallyProvisioned;
        return job;
    }

    public async Task<ProvisioningRollbackResult> RollbackProvisioningJobAsync(long actorUserId, long organisationId, long jobId, CancellationToken cancellationToken = default)
    {
        if (!_store.ProvisioningJobs.TryGetValue(jobId, out var job) || job.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Provisioning job does not belong to this organisation.");

        var result = new ProvisioningRollbackResult { JobId = jobId, Succeeded = true };
        foreach (var item in job.Items.Where(i => i.Status is ProvisioningItemStatus.Completed or ProvisioningItemStatus.PendingConfirmation))
        {
            if (!_handlers.TryGetValue(item.Category, out var handler)) continue;
            var removed = await handler.RollbackItemAsync(organisationId, item, cancellationToken);
            if (removed)
            {
                result.RemovedUnusedCount++;
            }
            else
            {
                result.PreservedReferencedCount++;
                result.PreservedReasons.Add($"Preserved '{item.TemplateName}' because it is operationally referenced by active schedules or employees.");
            }
        }

        job.Status = result.PreservedReferencedCount == 0 ? ProvisioningJobStatus.RolledBack : ProvisioningJobStatus.PartiallyProvisioned;
        return result;
    }

    // -------------------------------------------------------------------------
    // Organisation Template Centre: Import, Customise, 3-Way Compare & Upgrade
    // -------------------------------------------------------------------------
    public IReadOnlyList<OrganisationTemplateDto> ListOrganisationTemplates(long organisationId, TemplateCategory? category = null) =>
        _store.OrganisationTemplates.Values
            .Where(t => t.OrganisationId == organisationId && (!category.HasValue || t.Category == category.Value))
            .OrderBy(t => t.Category)
            .ThenBy(t => t.TemplateName)
            .ToList();

    public OrganisationTemplateDto ImportGlobalTemplate(long actorUserId, long organisationId, string globalTemplateCode, string? customLocalName = null, Dictionary<string, string>? customSettings = null)
    {
        var global = _store.FindGlobalTemplateByCode(globalTemplateCode)
                     ?? throw new KeyNotFoundException($"Global template '{globalTemplateCode}' not found.");
        var ver = global.Versions.FirstOrDefault(v => v.Status == TemplateLifecycleStatus.Published)
                  ?? throw new InvalidOperationException("Global template has no published version.");

        var localSettings = new Dictionary<string, string>(ver.Settings, StringComparer.OrdinalIgnoreCase);
        var isCustomised = false;
        if (customSettings is not null)
        {
            ValidateNoUnsafePayload(customSettings);
            foreach (var kv in customSettings)
            {
                if (!localSettings.TryGetValue(kv.Key, out var orig) || !string.Equals(orig, kv.Value, StringComparison.Ordinal))
                    isCustomised = true;
                localSettings[kv.Key] = kv.Value;
            }
        }

        var localId = _store.NextLocalTemplateId();
        var local = new OrganisationTemplateDto
        {
            LocalTemplateId = localId,
            OrganisationId = organisationId,
            GlobalTemplateId = global.GlobalTemplateId,
            GlobalTemplateCode = global.TemplateCode,
            AdoptedVersionNumber = ver.VersionNumber,
            TemplateCode = string.IsNullOrWhiteSpace(customLocalName) ? global.TemplateCode : $"{global.TemplateCode}_{localId}",
            TemplateName = string.IsNullOrWhiteSpace(customLocalName) ? global.TemplateName : customLocalName.Trim(),
            Category = global.Category,
            SourceType = "GlobalTemplate",
            CustomisationStatus = isCustomised ? CustomisationStatus.Customised : CustomisationStatus.Unmodified,
            AdoptedSourceSettings = new Dictionary<string, string>(ver.Settings, StringComparer.OrdinalIgnoreCase),
            CurrentLocalSettings = localSettings,
            ImportedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        _store.OrganisationTemplates[localId] = local;
        return local;
    }

    public OrganisationTemplateDto CustomiseOrganisationTemplate(long actorUserId, long organisationId, long localTemplateId, string newName, Dictionary<string, string> updatedSettings)
    {
        if (!_store.OrganisationTemplates.TryGetValue(localTemplateId, out var local) || local.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Template does not belong to this organisation.");

        ValidateNoUnsafePayload(updatedSettings);
        local.TemplateName = string.IsNullOrWhiteSpace(newName) ? local.TemplateName : newName.Trim();
        local.CurrentLocalSettings = new Dictionary<string, string>(updatedSettings, StringComparer.OrdinalIgnoreCase);
        local.CustomisationStatus = CustomisationStatus.Customised;
        local.PendingConfirmation = false;
        local.UpdatedAtUtc = DateTime.UtcNow;
        return local;
    }

    public void MarkTemplateOperationallyReferenced(long organisationId, long localTemplateId, int assignedEmployeeCount = 1)
    {
        if (_store.OrganisationTemplates.TryGetValue(localTemplateId, out var local) && local.OrganisationId == organisationId)
        {
            local.IsOperationallyReferenced = true;
            local.AssignedEmployeeCount = Math.Max(local.AssignedEmployeeCount, assignedEmployeeCount);
        }
    }

    public ThreeWayComparisonDto CompareTemplateWithLatestGlobal(long organisationId, long localTemplateId)
    {
        if (!_store.OrganisationTemplates.TryGetValue(localTemplateId, out var local) || local.OrganisationId != organisationId)
            throw new UnauthorizedAccessException("Template does not belong to this organisation.");

        if (!local.GlobalTemplateId.HasValue || !_store.GlobalTemplates.TryGetValue(local.GlobalTemplateId.Value, out var global))
            throw new InvalidOperationException("Template is organisation-custom and has no global source version.");

        var latest = global.Versions.FirstOrDefault(v => v.Status == TemplateLifecycleStatus.Published)
                     ?? global.Versions.OrderByDescending(v => v.VersionNumber).First();

        var allKeys = local.AdoptedSourceSettings.Keys
            .Union(local.CurrentLocalSettings.Keys, StringComparer.OrdinalIgnoreCase)
            .Union(latest.Settings.Keys, StringComparer.OrdinalIgnoreCase)
            .OrderBy(k => k);

        var fields = new List<ThreeWayFieldDiffDto>();
        foreach (var key in allKeys)
        {
            var orig = local.AdoptedSourceSettings.GetValueOrDefault(key, "-");
            var curr = local.CurrentLocalSettings.GetValueOrDefault(key, "-");
            var next = latest.Settings.GetValueOrDefault(key, "-");
            var locallyCustomised = !string.Equals(orig, curr, StringComparison.Ordinal);

            fields.Add(new ThreeWayFieldDiffDto
            {
                SettingKey = key,
                DisplayLabel = key,
                OriginalValue = orig,
                LocalValue = curr,
                NewGlobalValue = next,
                IsLocallyCustomised = locallyCustomised,
                AdoptNewGlobal = !locallyCustomised && !string.Equals(curr, next, StringComparison.Ordinal)
            });
        }

        return new ThreeWayComparisonDto
        {
            LocalTemplateId = localTemplateId,
            TemplateName = local.TemplateName,
            AdoptedVersion = local.AdoptedVersionNumber ?? 1,
            LatestGlobalVersion = latest.VersionNumber,
            Fields = fields
        };
    }

    public OrganisationTemplateDto ApplySelectiveUpgrade(long actorUserId, long organisationId, long localTemplateId, IEnumerable<string> settingKeysToAdopt)
    {
        var comparison = CompareTemplateWithLatestGlobal(organisationId, localTemplateId);
        var local = _store.OrganisationTemplates[localTemplateId];
        var global = _store.GlobalTemplates[local.GlobalTemplateId!.Value];
        var latest = global.Versions.First(v => v.VersionNumber == comparison.LatestGlobalVersion);

        var adoptSet = new HashSet<string>(settingKeysToAdopt, StringComparer.OrdinalIgnoreCase);
        foreach (var key in adoptSet)
        {
            if (latest.Settings.TryGetValue(key, out var newVal))
                local.CurrentLocalSettings[key] = newVal;
        }

        local.AdoptedVersionNumber = latest.VersionNumber;
        local.AdoptedSourceSettings = new Dictionary<string, string>(latest.Settings, StringComparer.OrdinalIgnoreCase);
        local.CustomisationStatus = local.CurrentLocalSettings.OrderBy(k => k.Key).SequenceEqual(latest.Settings.OrderBy(k => k.Key))
            ? CustomisationStatus.Unmodified
            : CustomisationStatus.Customised;
        local.UpdatedAtUtc = DateTime.UtcNow;
        return local;
    }

    // -------------------------------------------------------------------------
    // Rotation Templates & Default Work Arrangement Policies + Simulation
    // -------------------------------------------------------------------------
    public IReadOnlyList<RotationTemplateDto> ListRotationTemplates(long organisationId) =>
        _store.RotationTemplates.Values.Where(r => r.OrganisationId == organisationId).OrderBy(r => r.Name).ToList();

    public RotationTemplateDto SaveRotationTemplate(long actorUserId, long organisationId, RotationTemplateDto rotation)
    {
        if (rotation.RotationTemplateId <= 0)
            rotation.RotationTemplateId = _store.NextRotationId();
        rotation.OrganisationId = organisationId;
        _store.RotationTemplates[rotation.RotationTemplateId] = rotation;
        return rotation;
    }

    public IReadOnlyList<DefaultAssignmentPolicyDto> ListAssignmentPolicies(long organisationId) =>
        _store.AssignmentPolicies.Values.Where(p => p.OrganisationId == organisationId).OrderByDescending(p => p.Priority).ThenBy(p => p.PolicyName).ToList();

    public DefaultAssignmentPolicyDto SaveAssignmentPolicy(long actorUserId, long organisationId, DefaultAssignmentPolicyDto policy)
    {
        if (string.IsNullOrWhiteSpace(policy.WorkTemplateCode) == string.IsNullOrWhiteSpace(policy.RotationTemplateCode))
            throw new InvalidOperationException("Assignment policy must reference either a WorkTemplateCode or a RotationTemplateCode (mutually exclusive).");

        if (policy.PolicyId <= 0)
            policy.PolicyId = _store.NextPolicyId();
        policy.OrganisationId = organisationId;
        _store.AssignmentPolicies[policy.PolicyId] = policy;
        return policy;
    }

    public IReadOnlyList<PolicySimulationResultDto> SimulateAssignmentPolicies(long organisationId, IEnumerable<PolicySimulationEmployeeDto> employees)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var activePolicies = _store.AssignmentPolicies.Values
            .Where(p => p.OrganisationId == organisationId && p.IsActive && p.EffectiveFrom <= today && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value >= today))
            .OrderByDescending(p => p.Priority)
            .ThenByDescending(p => p.Conditions.Count)
            .ToList();

        var results = new List<PolicySimulationResultDto>();
        foreach (var emp in employees)
        {
            if (emp.HasApprovedIndividualArrangement)
            {
                results.Add(new PolicySimulationResultDto
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeName = emp.EmployeeName,
                    RecommendedArrangement = emp.ExistingArrangement,
                    PreservedIndividualOverride = true,
                    Explanation = ["Approved individual work arrangement takes highest precedence; no automatic change."]
                });
                continue;
            }

            var matched = activePolicies.Where(p => PolicyMatchesEmployee(p, emp)).ToList();
            if (matched.Count == 0)
            {
                results.Add(new PolicySimulationResultDto
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeName = emp.EmployeeName,
                    Explanation = ["No matching default assignment policy found."]
                });
                continue;
            }

            var topPriority = matched[0].Priority;
            var topSpecificity = matched[0].Conditions.Count;
            var tied = matched.Where(p => p.Priority == topPriority && p.Conditions.Count == topSpecificity).ToList();

            if (tied.Count > 1)
            {
                results.Add(new PolicySimulationResultDto
                {
                    EmployeeId = emp.EmployeeId,
                    EmployeeName = emp.EmployeeName,
                    HasConflict = true,
                    Explanation = [$"Conflict detected: {tied.Count} equally-ranked policies match ({string.Join(", ", tied.Select(t => t.PolicyName))}). Administrator review required."]
                });
                continue;
            }

            var winner = tied[0];
            results.Add(new PolicySimulationResultDto
            {
                EmployeeId = emp.EmployeeId,
                EmployeeName = emp.EmployeeName,
                RecommendedArrangement = winner.ArrangementLabel,
                MatchedPolicyName = winner.PolicyName,
                RecommendedMode = winner.AssignmentMode,
                Explanation = winner.Conditions.Select(c => $"{c.Field} {c.Operator} {c.Value}").ToList()
            });
        }

        return results;
    }

    // -------------------------------------------------------------------------
    // Onboarding Drafts & Dashboards
    // -------------------------------------------------------------------------
    public OnboardingDraftDto GetOrCreateOnboardingDraft(long organisationId) =>
        _store.OnboardingDrafts.GetOrAdd(organisationId, id => new OnboardingDraftDto
        {
            OrganisationId = id,
            OrganisationName = $"Organisation #{id}",
            SelectedTemplateCodes = ["WT_MORNING_SHIFT", "WT_EVENING_SHIFT", "WT_NIGHT_SHIFT", "WT_ADMIN_HOURS", "WT_LONG_DAY", "WT_LONG_NIGHT", "WT_ONCALL_DUTY"]
        });

    public OnboardingDraftDto SaveOnboardingDraft(OnboardingDraftDto draft)
    {
        draft.SavedAtUtc = DateTime.UtcNow;
        _store.OnboardingDrafts[draft.OrganisationId] = draft;
        return draft;
    }

    public PlatformProvisioningDashboardDto GetPlatformDashboard() =>
        new(
            _store.SolutionPacks.Values.Count(p => p.Status == TemplateLifecycleStatus.Published),
            _store.GlobalTemplates.Count,
            _store.Industries.Values.Count(i => i.IsActive),
            _store.OrganisationAdoptedPacks.Count,
            _store.ProvisioningJobs.Count,
            _store.ProvisioningJobs.Values.Count(j => j.Status == ProvisioningJobStatus.ProvisioningFailed));

    public TemplateCentreDashboardDto GetTemplateCentreDashboard(long organisationId)
    {
        var adoptedPacks = _store.OrganisationAdoptedPacks.TryGetValue(organisationId.ToString(), out var set) ? set.Count : 0;
        var localTemplates = _store.OrganisationTemplates.Values.Where(t => t.OrganisationId == organisationId).ToList();
        return new TemplateCentreDashboardDto(
            organisationId,
            adoptedPacks,
            localTemplates.Count,
            _store.GlobalTemplates.Count,
            localTemplates.Count(t => t.CustomisationStatus == CustomisationStatus.UpdateAvailable),
            localTemplates.Count(t => t.PendingConfirmation));
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private List<(GlobalTemplateDto Template, GlobalTemplateVersionDto Version)> ResolveDeduplicatedTemplates(ProvisioningContext context)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ordered = new List<(GlobalTemplateDto, GlobalTemplateVersionDto)>();

        void AddCode(string code)
        {
            if (!seen.Add(code)) return;
            var tpl = _store.FindGlobalTemplateByCode(code);
            var ver = tpl?.Versions.FirstOrDefault(v => v.Status == TemplateLifecycleStatus.Published);
            if (tpl is null || ver is null) return;

            foreach (var dep in ver.DependencyTemplateCodes)
                AddCode(dep);

            ordered.Add((tpl, ver));
        }

        if (context.SelectedTemplateCodes.Count > 0)
        {
            foreach (var tc in context.SelectedTemplateCodes)
                AddCode(tc);
        }
        else
        {
            foreach (var packCode in context.PackCodes)
            {
                var pack = _store.SolutionPacks.Values.FirstOrDefault(p => p.PackCode.Equals(packCode, StringComparison.OrdinalIgnoreCase));
                if (pack is null) continue;
                foreach (var item in pack.Items.OrderBy(i => i.ExecutionOrder))
                    AddCode(item.GlobalTemplateCode);
            }
        }

        return ordered;
    }

    private async Task<bool> IsFeatureEntitledAsync(long organisationId, string? featureKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(featureKey))
            return true;

        if (_iam is not null)
        {
            var org = _iam.GetOrEnsureOrganisation(organisationId);
            if (!org.SubscriptionActive)
                return false;
            if (org.EnabledEntitlements.Count > 0)
                return org.EnabledEntitlements.Contains(featureKey);
        }

        if (_entitlements is not null)
        {
            var res = await _entitlements.EvaluateAsync((int)organisationId, featureKey, true, ct);
            return res.IsSubscriptionEnabled;
        }

        return true;
    }

    private void RequirePlatformAdmin(long actorUserId, string action)
    {
        if (_iam is null) return;
        var user = _iam.GetGlobalUser(actorUserId);
        if (user is not null && !user.IsPlatformSuperAdmin)
            throw new UnauthorizedAccessException($"Action '{action}' requires Platform Super Administrator authority. Organisation administrators cannot modify global templates or packs.");
    }

    private static void ValidateNoUnsafePayload(Dictionary<string, string> settings)
    {
        foreach (var kv in settings)
        {
            var v = kv.Value ?? string.Empty;
            if (v.Contains("<script", StringComparison.OrdinalIgnoreCase) ||
                v.Contains("DROP TABLE", StringComparison.OrdinalIgnoreCase) ||
                v.Contains("EXEC(", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Unsafe script or SQL expression rejected in template setting '{kv.Key}'.");
            }
        }
    }

    private static bool PolicyMatchesEmployee(DefaultAssignmentPolicyDto policy, PolicySimulationEmployeeDto emp)
    {
        if (policy.Conditions.Count == 0) return true;
        foreach (var cond in policy.Conditions)
        {
            var actual = cond.Field.ToLowerInvariant() switch
            {
                "department" => emp.Department,
                "branch" => emp.Branch,
                "jobfamily" => emp.JobFamily,
                "position" => emp.Position,
                "employeecategory" => emp.EmployeeCategory,
                _ => string.Empty
            };

            if (cond.Operator.Equals("In", StringComparison.OrdinalIgnoreCase))
            {
                var set = cond.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (!set.Contains(actual, StringComparer.OrdinalIgnoreCase)) return false;
            }
            else if (!string.Equals(actual, cond.Value, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }
}
