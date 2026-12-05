using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using HRM.Application.Interfaces.EmploymentPolicies;
using HRM.Core.DTOs.EmploymentPolicies;

namespace HRM.Application.Services.EmploymentPolicies;

/// <summary>
/// Centralised, organisation-isolated, versioned, effective-dated Employment Policy Engine.
/// Enforces mandatory jurisdiction statutory compliance rules, explicit scope precedence,
/// safe formula validation, caching with invalidation, simulation, and conflict explanations.
/// </summary>
public sealed partial class EmploymentPolicyEngine :
    IEmploymentPolicyResolver,
    IEmploymentPolicyService,
    IEmploymentPolicyValidationService,
    IStatutoryComplianceService,
    IEmploymentPolicySimulationService
{
    private readonly ConcurrentDictionary<int, JurisdictionComplianceRuleDto> _statutoryRules = new();
    private readonly ConcurrentDictionary<int, EmploymentPolicyDto> _policies = new();
    private readonly ConcurrentDictionary<string, ResolvedEmploymentPolicyDto> _resolutionCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentBag<(DateTime OccurredAtUtc, int OrganisationId, int ActorUserId, string Action, string Details)> _auditTrail = new();

    private int _nextRuleId = 1;
    private int _nextPolicyId = 1;

    private static readonly HashSet<string> AllowedFormulaIdentifiers = new(StringComparer.OrdinalIgnoreCase)
    {
        "BASIC", "GROSS", "KPI_SCORE", "DAYS_WORKED", "HOURS_WORKED", "TENURE_YEARS", "TARGET_PCT", "MIN", "MAX"
    };

    private static readonly IReadOnlyList<PolicyTemplateDto> StarterTemplates =
    [
        new() { TemplateCode = "CIVIL_SERVICE", Name = "Civil Service Baseline", SuggestedClassification = OrganisationClassification.GovernmentMinistry, Description = "Editable starting template preserving standard Civil Service employment structures.", DefaultRegimes = [EmploymentRegimeType.CivilService, EmploymentRegimeType.Contractual], StarterParameters = new() { ["PayrollCycle"] = "Monthly", ["SalaryProgression"] = "FixedStep", ["OvertimePolicy"] = "CivilServicePolicy" } },
        new() { TemplateCode = "SOE_STANDARD", Name = "State-Owned Enterprise (SOE)", SuggestedClassification = OrganisationClassification.StateOwnedEnterprise, Description = "Editable SOE framework supporting corporate bands, executive governance, shift & office regimes, and performance incentives.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Executive, EmploymentRegimeType.Contractual, EmploymentRegimeType.Seasonal], StarterParameters = new() { ["PayrollCycle"] = "Monthly", ["SalaryProgression"] = "FlexibleBand", ["PerformanceBonusEligible"] = "true" } },
        new() { TemplateCode = "CORPORATE_OFFICE", Name = "Corporate Office", SuggestedClassification = OrganisationClassification.PrivateLimitedCompany, Description = "Editable corporate office template with flexible working hours, band-based pay, and annual KPI reviews.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Executive, EmploymentRegimeType.Internship], StarterParameters = new() { ["PayrollCycle"] = "Monthly", ["WorkArrangement"] = "HybridFlexible" } },
        new() { TemplateCode = "CORPORATE_SHIFT", Name = "Corporate Shift-Based Operations", SuggestedClassification = OrganisationClassification.PublicCorporation, Description = "Editable template for utilities, logistics, and 24/7 operational shift enterprises.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Contractual, EmploymentRegimeType.Temporary], StarterParameters = new() { ["WorkArrangement"] = "RotatingShifts", ["ShiftAllowanceEligible"] = "true" } },
        new() { TemplateCode = "HOLDING_GROUP", Name = "Holding Company & Subsidiaries", SuggestedClassification = OrganisationClassification.HoldingCompany, Description = "Editable group template supporting entity-level policies and consolidated executive oversight.", DefaultRegimes = [EmploymentRegimeType.Executive, EmploymentRegimeType.Corporate], StarterParameters = new() { ["BoardApprovalThreshold"] = "100000" } },
        new() { TemplateCode = "PRIVATE_SME", Name = "Private Company", SuggestedClassification = OrganisationClassification.PrivateLimitedCompany, Description = "Editable commercial template for private limited companies.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Contractual, EmploymentRegimeType.Expatriate], StarterParameters = new() { ["PayrollCycle"] = "Monthly" } },
        new() { TemplateCode = "HOSPITALITY_RESORT", Name = "Hospitality & Tourism Establishment", SuggestedClassification = OrganisationClassification.HospitalityAndTourism, Description = "Editable resort/hospitality template with service charge distribution, island rotations, and expatriate regimes.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Expatriate, EmploymentRegimeType.Seasonal], StarterParameters = new() { ["ServiceChargeEnabled"] = "true", ["WorkArrangement"] = "IslandRotation" } },
        new() { TemplateCode = "EDUCATIONAL", Name = "Educational Institution", SuggestedClassification = OrganisationClassification.EducationalInstitution, Description = "Editable academic calendar and faculty/staff employment template.", DefaultRegimes = [EmploymentRegimeType.Corporate, EmploymentRegimeType.Contractual, EmploymentRegimeType.Temporary], StarterParameters = new() { ["AcademicTermSchedules"] = "true" } },
        new() { TemplateCode = "NGO", Name = "Non-Governmental Organisation", SuggestedClassification = OrganisationClassification.NonGovernmentalOrganisation, Description = "Editable grant-funded and project-based employment template.", DefaultRegimes = [EmploymentRegimeType.Contractual, EmploymentRegimeType.Corporate, EmploymentRegimeType.Internship], StarterParameters = new() { ["ProjectCostAllocation"] = "true" } }
    ];

    public IReadOnlyList<PolicyTemplateDto> GetStarterTemplates() => StarterTemplates;

    public IReadOnlyList<(DateTime OccurredAtUtc, int OrganisationId, int ActorUserId, string Action, string Details)> GetAuditTrail(int organisationId)
        => _auditTrail.Where(a => a.OrganisationId == organisationId).OrderByDescending(a => a.OccurredAtUtc).ToList();

    // -------------------------------------------------------------------------
    // Statutory Compliance Rules (Independently Versioned per Jurisdiction)
    // -------------------------------------------------------------------------
    public Task<JurisdictionComplianceRuleDto> SaveRuleAsync(JurisdictionComplianceRuleDto rule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (rule.RuleId <= 0) rule.RuleId = Interlocked.Increment(ref _nextRuleId);
        rule.JurisdictionCode = rule.JurisdictionCode.Trim().ToUpperInvariant();
        _statutoryRules[rule.RuleId] = rule;
        _resolutionCache.Clear();
        return Task.FromResult(rule);
    }

    public Task<IReadOnlyList<JurisdictionComplianceRuleDto>> GetRulesAsync(
        string jurisdictionCode,
        EmploymentPolicyType? policyType = null,
        DateTime? effectiveDate = null,
        CancellationToken cancellationToken = default)
    {
        var jCode = jurisdictionCode.Trim().ToUpperInvariant();
        var asOf = (effectiveDate ?? DateTime.UtcNow).Date;

        IReadOnlyList<JurisdictionComplianceRuleDto> list = _statutoryRules.Values
            .Where(r =>
                r.JurisdictionCode.Equals(jCode, StringComparison.OrdinalIgnoreCase) &&
                (!policyType.HasValue || r.PolicyType == policyType.Value) &&
                r.EffectiveFrom.Date <= asOf &&
                (!r.EffectiveTo.HasValue || r.EffectiveTo.Value.Date >= asOf))
            .OrderBy(r => r.RuleCode)
            .ToList();
        return Task.FromResult(list);
    }

    public async Task<PolicyValidationResultDto> ValidateAgainstStatutoryRulesAsync(
        EmploymentPolicyDto policy,
        CancellationToken cancellationToken = default)
    {
        var result = new PolicyValidationResultDto();
        var rules = await GetRulesAsync(policy.JurisdictionCode, policy.PolicyType, policy.EffectiveFrom, cancellationToken);

        foreach (var rule in rules)
        {
            if (!rule.IsVerifiedRegulatorySource)
            {
                result.Warnings.Add($"Compliance rule '{rule.RuleCode}' ({rule.LegalSourceReference}) is configured but not marked as an independently verified regulatory source.");
            }

            if (!policy.Parameters.TryGetValue(rule.ParameterKey, out var rawVal)) continue;
            if (!decimal.TryParse(rawVal, NumberStyles.Any, CultureInfo.InvariantCulture, out var numericVal)) continue;

            bool violated = rule.ConstraintOperator.ToLowerInvariant() switch
            {
                "min" => numericVal < rule.RequiredValue,
                "max" => numericVal > rule.RequiredValue,
                "exact" => numericVal != rule.RequiredValue,
                _ => false
            };

            if (violated)
            {
                var msg = $"Statutory conflict [{rule.RuleCode}]: Parameter '{rule.ParameterKey}' ({numericVal}) violates mandatory {rule.JurisdictionCode} requirement ({rule.ConstraintOperator} {rule.RequiredValue}; ref: {rule.LegalSourceReference}).";
                if (rule.IsMandatory)
                    result.Violations.Add(msg);
                else
                    result.Warnings.Add(msg);
            }
        }

        return result;
    }

    // -------------------------------------------------------------------------
    // Policy Validation & Safe Formula Engine
    // -------------------------------------------------------------------------
    public async Task<PolicyValidationResultDto> ValidatePolicyAsync(EmploymentPolicyDto policy, CancellationToken cancellationToken = default)
    {
        var result = await ValidateAgainstStatutoryRulesAsync(policy, cancellationToken);
        if (string.IsNullOrWhiteSpace(policy.PolicyCode))
            result.Violations.Add("PolicyCode is required.");
        if (string.IsNullOrWhiteSpace(policy.PolicyName))
            result.Violations.Add("PolicyName is required.");
        if (policy.EffectiveTo.HasValue && policy.EffectiveTo.Value.Date < policy.EffectiveFrom.Date)
            result.Violations.Add("EffectiveTo cannot precede EffectiveFrom.");

        if (policy.Parameters.TryGetValue("CalculationFormula", out var formula) && !string.IsNullOrWhiteSpace(formula))
        {
            if (!ValidateSafeFormulaExpression(formula, out var formulaError))
            {
                result.Violations.Add($"Unsafe or invalid formula: {formulaError}");
            }
        }

        return result;
    }

    public bool ValidateSafeFormulaExpression(string formula, out string? errorMessage)
    {
        errorMessage = null;
        if (string.IsNullOrWhiteSpace(formula))
        {
            errorMessage = "Formula cannot be empty.";
            return false;
        }

        if (!SafeFormulaCharsRegex().IsMatch(formula))
        {
            errorMessage = "Formula contains prohibited characters. Only numbers, arithmetic operators (+ - * / ( )), and approved identifiers are permitted.";
            return false;
        }

        foreach (Match match in IdentifierRegex().Matches(formula))
        {
            var token = match.Value;
            if (!AllowedFormulaIdentifiers.Contains(token))
            {
                errorMessage = $"Identifier '{token}' is not in the allowlisted payroll formula variables.";
                return false;
            }
        }

        return true;
    }

    // -------------------------------------------------------------------------
    // Policy Lifecycle (Draft, Duplicate, Activate with Statutory Enforcement)
    // -------------------------------------------------------------------------
    public Task<EmploymentPolicyDto> CreateOrUpdateDraftAsync(
        int organisationId,
        EmploymentPolicyDto policy,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (organisationId <= 0) throw new ArgumentOutOfRangeException(nameof(organisationId));
        ArgumentNullException.ThrowIfNull(policy);

        if (policy.PolicyId > 0 && _policies.TryGetValue(policy.PolicyId, out var existing))
        {
            if (existing.OrganisationId != organisationId)
                throw new UnauthorizedAccessException("Cannot modify an employment policy belonging to another organisation.");
            if (existing.Status == PolicyStatus.Active)
                throw new InvalidOperationException("Active policies are immutable. Create a new version or duplicate as a draft.");
        }
        else
        {
            policy.PolicyId = Interlocked.Increment(ref _nextPolicyId);
        }

        policy.OrganisationId = organisationId;
        policy.Status = PolicyStatus.Draft;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        _policies[policy.PolicyId] = policy;
        InvalidateOrgCache(organisationId);

        _auditTrail.Add((DateTime.UtcNow, organisationId, actorUserId, "POLICY_DRAFT_SAVED", $"Saved draft policy '{policy.PolicyCode}' v{policy.VersionNumber}."));
        return Task.FromResult(policy);
    }

    public Task<EmploymentPolicyDto> DuplicateFrameworkAsDraftAsync(
        int organisationId,
        int sourcePolicyId,
        string newPolicyCode,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!_policies.TryGetValue(sourcePolicyId, out var source) || source.OrganisationId != organisationId)
            throw new KeyNotFoundException("Source policy not found for this organisation.");

        var copy = new EmploymentPolicyDto
        {
            PolicyId = Interlocked.Increment(ref _nextPolicyId),
            OrganisationId = organisationId,
            LegalEntityId = source.LegalEntityId,
            FrameworkCode = source.FrameworkCode,
            PolicyCode = newPolicyCode.Trim().ToUpperInvariant(),
            PolicyName = $"{source.PolicyName} (Draft Copy)",
            PolicyType = source.PolicyType,
            ScopeLevel = source.ScopeLevel,
            TargetRegime = source.TargetRegime,
            TargetBusinessUnitId = source.TargetBusinessUnitId,
            TargetEmployeeCategory = source.TargetEmployeeCategory,
            JurisdictionCode = source.JurisdictionCode,
            VersionNumber = source.VersionNumber + 1,
            Status = PolicyStatus.Draft,
            EffectiveFrom = DateTime.UtcNow.Date,
            Parameters = new Dictionary<string, string>(source.Parameters, StringComparer.OrdinalIgnoreCase)
        };

        _policies[copy.PolicyId] = copy;
        _auditTrail.Add((DateTime.UtcNow, organisationId, actorUserId, "POLICY_DUPLICATED", $"Duplicated policy #{sourcePolicyId} into draft #{copy.PolicyId} ({copy.PolicyCode})."));
        return Task.FromResult(copy);
    }

    public async Task<EmploymentPolicyDto> ActivatePolicyAsync(
        int organisationId,
        int policyId,
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!_policies.TryGetValue(policyId, out var policy) || policy.OrganisationId != organisationId)
            throw new KeyNotFoundException("Policy not found for this organisation.");

        var validation = await ValidatePolicyAsync(policy, cancellationToken);
        if (!validation.IsValid)
        {
            var reason = string.Join(" | ", validation.Violations);
            _auditTrail.Add((DateTime.UtcNow, organisationId, actorUserId, "POLICY_ACTIVATION_REJECTED", $"Rejected activation of '{policy.PolicyCode}': {reason}"));
            throw new InvalidOperationException($"Policy activation rejected: {reason}");
        }

        policy.Status = PolicyStatus.Active;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        InvalidateOrgCache(organisationId);

        _auditTrail.Add((DateTime.UtcNow, organisationId, actorUserId, "POLICY_ACTIVATED", $"Activated policy '{policy.PolicyCode}' v{policy.VersionNumber} effective {policy.EffectiveFrom:yyyy-MM-dd}."));
        return policy;
    }

    public Task<IReadOnlyList<EmploymentPolicyDto>> ListPoliciesAsync(
        int organisationId,
        EmploymentPolicyType? policyType = null,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<EmploymentPolicyDto> list = _policies.Values
            .Where(p => p.OrganisationId == organisationId && (!policyType.HasValue || p.PolicyType == policyType.Value))
            .OrderBy(p => p.PolicyType)
            .ThenBy(p => p.ScopeLevel)
            .ThenByDescending(p => p.VersionNumber)
            .ToList();
        return Task.FromResult(list);
    }

    public Task<OrganisationPolicyOverviewDto> GetOverviewAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        var orgPolicies = _policies.Values.Where(p => p.OrganisationId == organisationId).ToList();
        var activeRegimes = orgPolicies.Where(p => p.Status == PolicyStatus.Active && p.TargetRegime.HasValue).Select(p => p.TargetRegime!.Value).Distinct().Count();

        return Task.FromResult(new OrganisationPolicyOverviewDto
        {
            OrganisationId = organisationId,
            ActiveRegimesCount = activeRegimes,
            ActivePoliciesCount = orgPolicies.Count(p => p.Status == PolicyStatus.Active),
            DraftPoliciesCount = orgPolicies.Count(p => p.Status == PolicyStatus.Draft),
            PendingApprovalsCount = orgPolicies.Count(p => p.Status == PolicyStatus.PendingReview)
        });
    }

    // -------------------------------------------------------------------------
    // Dynamic Policy Resolution with Precedence, Statutory Constraints & Caching
    // -------------------------------------------------------------------------
    public async Task<ResolvedEmploymentPolicyDto> ResolveAsync(EmploymentPolicyContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        var cacheKey = $"{context.OrganisationId}|{context.LegalEntityId}|{context.EmploymentRegime}|{context.BusinessUnitId}|{context.EmployeeCategory}|{context.JobId}|{context.ContractId}|{context.IndividualId}|{context.JurisdictionCode}|{context.PolicyType}|{context.EffectiveDate:yyyyMMdd}";
        if (_resolutionCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var resolved = await ResolveCoreAsync(context, candidateDraftPolicy: null, cancellationToken);
        _resolutionCache[cacheKey] = resolved;
        return resolved;
    }

    public Task<ResolvedEmploymentPolicyDto> SimulateAsync(
        EmploymentPolicyContext context,
        EmploymentPolicyDto? candidateDraftPolicy = null,
        CancellationToken cancellationToken = default)
        => ResolveCoreAsync(context, candidateDraftPolicy, cancellationToken);

    public BackdatedAdjustmentPreviewDto CalculateBackdatedRetroactiveDelta(
        int originalPayrollRunId,
        decimal originalAmount,
        decimal newPolicyAmount,
        string currencyCode)
    {
        return new BackdatedAdjustmentPreviewDto
        {
            OriginalPayrollRunId = originalPayrollRunId,
            OriginalPayrollRemainsImmutable = true,
            OriginalAmount = Math.Round(originalAmount, 2, MidpointRounding.AwayFromZero),
            RecalculatedAmount = Math.Round(newPolicyAmount, 2, MidpointRounding.AwayFromZero),
            CurrencyCode = currencyCode,
            Explanation = $"Original PayrollRun #{originalPayrollRunId} remains immutable; difference ({newPolicyAmount - originalAmount:N2} {currencyCode}) will be posted as a controlled retroactive adjustment."
        };
    }

    private async Task<ResolvedEmploymentPolicyDto> ResolveCoreAsync(
        EmploymentPolicyContext context,
        EmploymentPolicyDto? candidateDraftPolicy,
        CancellationToken cancellationToken)
    {
        var asOf = context.EffectiveDate.Date;
        var matching = _policies.Values
            .Where(p =>
                p.OrganisationId == context.OrganisationId &&
                p.PolicyType == context.PolicyType &&
                p.Status == PolicyStatus.Active &&
                p.EffectiveFrom.Date <= asOf &&
                (!p.EffectiveTo.HasValue || p.EffectiveTo.Value.Date >= asOf) &&
                MatchesScope(p, context))
            .ToList();

        if (candidateDraftPolicy is not null &&
            candidateDraftPolicy.OrganisationId == context.OrganisationId &&
            candidateDraftPolicy.PolicyType == context.PolicyType &&
            MatchesScope(candidateDraftPolicy, context))
        {
            matching.Add(candidateDraftPolicy);
        }

        // Order from broadest scope to most specific scope so specific scopes refine broader ones.
        var ordered = matching
            .OrderBy(p => p.ScopeLevel)
            .ThenBy(p => p.EffectiveFrom)
            .ThenBy(p => p.VersionNumber)
            .ToList();

        var mergedParams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var appliedExceptions = new List<string>();
        var precedenceTrace = new List<string>();

        foreach (var p in ordered)
        {
            foreach (var kv in p.Parameters)
            {
                mergedParams[kv.Key] = kv.Value;
            }
            precedenceTrace.Add($"{p.ScopeLevel}:{p.PolicyCode}(v{p.VersionNumber})");
            if (p.ScopeLevel == PolicyScopeLevel.ApprovedException)
            {
                appliedExceptions.Add($"{p.PolicyCode} (v{p.VersionNumber})");
            }
        }

        // Enforce mandatory jurisdiction statutory floors/ceilings so statutory obligations are never silently overridden.
        var statutoryRules = await GetRulesAsync(context.JurisdictionCode, context.PolicyType, asOf, cancellationToken);
        var statutoryConstraints = new List<string>();
        foreach (var rule in statutoryRules)
        {
            statutoryConstraints.Add($"{rule.RuleCode}: {rule.ParameterKey} {rule.ConstraintOperator} {rule.RequiredValue} ({rule.LegalSourceReference})");
            if (rule.IsMandatory && mergedParams.TryGetValue(rule.ParameterKey, out var valStr) &&
                decimal.TryParse(valStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
            {
                if (rule.ConstraintOperator.Equals("Min", StringComparison.OrdinalIgnoreCase) && val < rule.RequiredValue)
                {
                    mergedParams[rule.ParameterKey] = rule.RequiredValue.ToString(CultureInfo.InvariantCulture);
                    precedenceTrace.Add($"StatutoryFloorEnforced:{rule.RuleCode}");
                }
                else if (rule.ConstraintOperator.Equals("Max", StringComparison.OrdinalIgnoreCase) && val > rule.RequiredValue)
                {
                    mergedParams[rule.ParameterKey] = rule.RequiredValue.ToString(CultureInfo.InvariantCulture);
                    precedenceTrace.Add($"StatutoryCeilingEnforced:{rule.RuleCode}");
                }
            }
        }

        var winning = ordered.LastOrDefault();
        return new ResolvedEmploymentPolicyDto
        {
            ResolvedPolicyId = winning?.PolicyId ?? 0,
            PolicyCode = winning?.PolicyCode ?? "STATUTORY_BASELINE",
            PolicyName = winning?.PolicyName ?? "Jurisdiction Statutory Baseline",
            PolicyVersion = winning?.VersionNumber ?? 1,
            EffectiveDate = asOf,
            PolicySource = winning?.ScopeLevel ?? PolicyScopeLevel.JurisdictionStatutory,
            ApplicableStatutoryConstraints = statutoryConstraints,
            AppliedExceptions = appliedExceptions,
            ConflictResolutionExplanation = precedenceTrace.Count == 0
                ? "Resolved from jurisdiction statutory baseline."
                : $"Precedence chain applied: {string.Join(" -> ", precedenceTrace)}",
            Parameters = mergedParams
        };
    }

    private static bool MatchesScope(EmploymentPolicyDto policy, EmploymentPolicyContext context)
    {
        if (policy.LegalEntityId.HasValue && context.LegalEntityId != policy.LegalEntityId) return false;
        if (policy.TargetRegime.HasValue && context.EmploymentRegime != policy.TargetRegime) return false;
        if (policy.TargetBusinessUnitId.HasValue && context.BusinessUnitId != policy.TargetBusinessUnitId) return false;
        if (!string.IsNullOrWhiteSpace(policy.TargetEmployeeCategory) &&
            !policy.TargetEmployeeCategory.Equals(context.EmployeeCategory, StringComparison.OrdinalIgnoreCase)) return false;
        if (policy.TargetJobId.HasValue && context.JobId != policy.TargetJobId) return false;
        if (policy.TargetContractId.HasValue && context.ContractId != policy.TargetContractId) return false;
        if (policy.TargetIndividualId.HasValue && context.IndividualId != policy.TargetIndividualId) return false;
        return true;
    }

    private void InvalidateOrgCache(int organisationId)
    {
        var prefix = $"{organisationId}|";
        foreach (var key in _resolutionCache.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
                _resolutionCache.TryRemove(key, out _);
        }
    }

    [GeneratedRegex(@"^[0-9A-Za-z_\.\s\+\-\*\/\(\),]+$", RegexOptions.Compiled)]
    private static partial Regex SafeFormulaCharsRegex();

    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*", RegexOptions.Compiled)]
    private static partial Regex IdentifierRegex();
}
