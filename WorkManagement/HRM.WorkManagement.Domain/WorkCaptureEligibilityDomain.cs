using HRM.WorkManagement.Contracts;

namespace HRM.WorkManagement.Domain;

/// <summary>
/// Pure domain policy rules for semantic work capture eligibility, PHI/confidentiality redaction,
/// and anti-self-approval invariants.
/// </summary>
public static class WorkCaptureEligibilityDomain
{
    private static readonly HashSet<string> AlwaysExcludedEventTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "User.LoggedIn",
        "Dashboard.Viewed",
        "Page.Opened",
        "Notification.Received",
        "Attendance.ClockIn",
        "Attendance.ClockOut",
        "Payslip.Downloaded",
        "Profile.UpdatedOwn",
        "System.Maintenance"
    };

    public static (bool Eligible, string Reason) EvaluateEligibility(WorkCaptureEventDto evt, bool excludeSelfService)
    {
        if (evt.IsSystemAutomated)
            return (false, "Excluded: automated background or system maintenance process.");

        if (AlwaysExcludedEventTypes.Contains(evt.EventType))
            return (false, $"Excluded: '{evt.EventType}' is a routine navigation/self-service event, not a work deliverable.");

        // Context-based self-service exclusion (even if the actor is an HR officer!)
        if (excludeSelfService)
        {
            if (evt.IsSelfServiceAction)
                return (false, "Excluded: personal self-service submission does not earn work credit.");

            if (evt.SubjectEmployeeId.HasValue && evt.SubjectEmployeeId.Value == evt.ActorEmployeeId)
                return (false, "Excluded: actor and subject employee are identical (personal self-service context).");
        }

        return (true, "Eligible semantic business contribution.");
    }

    /// <summary>
    /// Redacts clinical/patient or confidential financial payloads so sensitive data is never copied into performance records.
    /// </summary>
    public static (string SafeSummary, ConfidentialityLevel Level) BuildSafeSummary(WorkCaptureEventDto evt, ConfidentialityLevel ruleLevel)
    {
        if (evt.ContainsClinicalOrPatientData)
        {
            return ($"Clinical service duty completed (Ref: {evt.SourceRecordId}; patient details excluded)", ConfidentialityLevel.ClinicalProtected);
        }

        if (evt.IsConfidentialSource || ruleLevel == ConfidentialityLevel.ConfidentialRedacted)
        {
            return ($"Confidential {evt.SourceModule} contribution verified (Ref: {evt.SourceRecordId})", ConfidentialityLevel.ConfidentialRedacted);
        }

        return (string.IsNullOrWhiteSpace(evt.Summary) ? $"{evt.EventType} ({evt.SourceRecordId})" : evt.Summary, ruleLevel);
    }

    public static void EnsureNotSelfApproval(long ownerEmployeeId, long approverUserId, string context)
    {
        if (ownerEmployeeId == approverUserId)
            throw new UnauthorizedAccessException($"Self-approval is prohibited for {context}.");
    }
}
