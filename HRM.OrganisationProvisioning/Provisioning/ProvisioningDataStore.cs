using System.Collections.Concurrent;
using HRM.OrganisationProvisioning.Contracts;
using HRM.OrganisationProvisioning.Industries;

namespace HRM.OrganisationProvisioning.Provisioning;

public sealed class ProvisioningDataStore
{
    public ConcurrentDictionary<long, IndustryDto> Industries { get; } = new();
    public ConcurrentDictionary<string, OperatingModelDto> OperatingModels { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<long, GlobalTemplateDto> GlobalTemplates { get; } = new();
    public ConcurrentDictionary<long, SolutionPackDto> SolutionPacks { get; } = new();

    public ConcurrentDictionary<long, OrganisationTemplateDto> OrganisationTemplates { get; } = new();
    public ConcurrentDictionary<string, HashSet<string>> OrganisationAdoptedPacks { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<long, RotationTemplateDto> RotationTemplates { get; } = new();
    public ConcurrentDictionary<long, DefaultAssignmentPolicyDto> AssignmentPolicies { get; } = new();
    public ConcurrentDictionary<long, ProvisioningJobDto> ProvisioningJobs { get; } = new();
    public ConcurrentDictionary<long, OnboardingDraftDto> OnboardingDrafts { get; } = new();

    private long _nextIndustryId = 1000;
    private long _nextGlobalTemplateId = 1000;
    private long _nextPackId = 1000;
    private long _nextLocalTemplateId = 5000;
    private long _nextRotationId = 5000;
    private long _nextPolicyId = 5000;
    private long _nextJobId = 1000;
    private long _nextJobItemId = 10000;

    public long NextIndustryId() => Interlocked.Increment(ref _nextIndustryId);
    public long NextGlobalTemplateId() => Interlocked.Increment(ref _nextGlobalTemplateId);
    public long NextPackId() => Interlocked.Increment(ref _nextPackId);
    public long NextLocalTemplateId() => Interlocked.Increment(ref _nextLocalTemplateId);
    public long NextRotationId() => Interlocked.Increment(ref _nextRotationId);
    public long NextPolicyId() => Interlocked.Increment(ref _nextPolicyId);
    public long NextJobId() => Interlocked.Increment(ref _nextJobId);
    public long NextJobItemId() => Interlocked.Increment(ref _nextJobItemId);

    public void AdvanceRestoredSequences(long templateId, long rotationId, long policyId, long jobId, long jobItemId)
    {
        Advance(ref _nextLocalTemplateId, templateId);
        Advance(ref _nextRotationId, rotationId);
        Advance(ref _nextPolicyId, policyId);
        Advance(ref _nextJobId, jobId);
        Advance(ref _nextJobItemId, jobItemId);
    }
    private static void Advance(ref long sequence, long value)
    {
        long current;
        do { current = Interlocked.Read(ref sequence); if (current >= value) return; }
        while (Interlocked.CompareExchange(ref sequence, value, current) != current);
    }

    public ProvisioningDataStore()
    {
        foreach (var ind in ProvisioningSeedCatalogue.BuildIndustries())
            Industries[ind.IndustryId] = ind;

        foreach (var om in ProvisioningSeedCatalogue.BuildOperatingModels())
            OperatingModels[om.Code] = om;

        foreach (var tpl in ProvisioningSeedCatalogue.BuildGlobalTemplates())
            GlobalTemplates[tpl.GlobalTemplateId] = tpl;

        foreach (var pack in ProvisioningSeedCatalogue.BuildSolutionPacks())
            SolutionPacks[pack.SolutionPackId] = pack;

        // Seed a realistic default Healthcare Nursing Rotation for Org 1 so the Rotation Designer & Policy Builder work immediately
        RotationTemplates[1] = new RotationTemplateDto
        {
            RotationTemplateId = 1,
            OrganisationId = 1,
            Code = "ROT_NURSING_8DAY",
            Name = "Emergency Nursing Rotation",
            IndustryHint = "Healthcare",
            Slots =
            [
                new() { DayIndex = 1, ShiftCode = "M", ShiftLabel = "Morning", Hours = 8 },
                new() { DayIndex = 2, ShiftCode = "M", ShiftLabel = "Morning", Hours = 8 },
                new() { DayIndex = 3, ShiftCode = "E", ShiftLabel = "Evening", Hours = 8 },
                new() { DayIndex = 4, ShiftCode = "E", ShiftLabel = "Evening", Hours = 8 },
                new() { DayIndex = 5, ShiftCode = "N", ShiftLabel = "Night", Hours = 8 },
                new() { DayIndex = 6, ShiftCode = "N", ShiftLabel = "Night", Hours = 8 },
                new() { DayIndex = 7, ShiftCode = "O", ShiftLabel = "Off", Hours = 0 },
                new() { DayIndex = 8, ShiftCode = "O", ShiftLabel = "Off", Hours = 0 }
            ]
        };

        AssignmentPolicies[1] = new DefaultAssignmentPolicyDto
        {
            PolicyId = 1,
            OrganisationId = 1,
            PolicyName = "Emergency Nursing Default",
            Description = "Assigns 8-day clinical rotation as a Draft Roster for Emergency Nursing staff.",
            Conditions =
            [
                new() { Field = "Department", Operator = "Equals", Value = "Emergency" },
                new() { Field = "JobFamily", Operator = "Equals", Value = "Nursing" }
            ],
            RotationTemplateCode = "ROT_NURSING_8DAY",
            ArrangementLabel = "Emergency Nursing Rotation",
            AssignmentMode = AssignmentMode.DraftRoster,
            Priority = 100
        };
    }

    public GlobalTemplateDto? FindGlobalTemplateByCode(string code) =>
        GlobalTemplates.Values.FirstOrDefault(t => t.TemplateCode.Equals(code, StringComparison.OrdinalIgnoreCase));
}
