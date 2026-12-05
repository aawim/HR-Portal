namespace HRM.WorkManagement.Contracts;

public enum WorkOperatingMode
{
    Essential = 1,
    Professional = 2,
    Enterprise = 3
}

public enum PlanningClassification
{
    Planned = 1,
    Unplanned = 2
}

public enum WorkNature
{
    Operational = 1,
    Administrative = 2,
    Strategic = 3,
    Supervisory = 4,
    Technical = 5,
    ServiceDelivery = 6,
    ProjectRelated = 7,
    Research = 8,
    Compliance = 9,
    Training = 10,
    Maintenance = 11,
    CustomerService = 12,
    EmergencyResponse = 13,
    Collaborative = 14
}

public enum WorkSourceType
{
    EmployeeCreated = 1,
    SupervisorAssigned = 2,
    AutomaticallyCaptured = 3,
    ProjectManagement = 4,
    HelpDesk = 5,
    ExternalIntegration = 6,
    RecurringGenerator = 7,
    Imported = 8
}

public enum ExecutionPattern
{
    OneTime = 1,
    Recurring = 2,
    Continuous = 3,
    MultiDay = 4,
    MilestoneBased = 5,
    TransactionBased = 6
}

public enum WorkPlanStatus
{
    Draft = 1,
    Submitted = 2,
    SupervisorReview = 3,
    Approved = 4,
    Active = 5,
    PeriodicReview = 6,
    Revised = 7,
    Completed = 8,
    Archived = 9
}

public enum WorkItemStatus
{
    Draft = 1,
    Assigned = 2,
    Accepted = 3,
    InProgress = 4,
    Completed = 5,
    SubmittedForVerification = 6,
    PendingApproval = 7,
    Approved = 8,
    EvaluationEligible = 9,
    ReturnedForCorrection = 10,
    Rejected = 11,
    Cancelled = 12,
    Disputed = 13,
    Archived = 14
}

public enum CaptureGranularity
{
    IndividualTransaction = 1,
    DailyAggregation = 2,
    WeeklyAggregation = 3,
    OutcomeBased = 4,
    MilestoneBased = 5,
    ExistingWorkItemUpdate = 6
}

public enum WorkApprovalMethod
{
    IndividualApproval = 1,
    BatchApproval = 2,
    SourceBasedVerification = 3,
    MultiLevelApproval = 4,
    ExceptionBasedReview = 5
}

public enum ConfidentialityLevel
{
    Standard = 1,
    InternalRestricted = 2,
    ConfidentialRedacted = 3,
    ClinicalProtected = 4
}

public enum RecurrenceFrequency
{
    Daily = 1,
    Weekly = 2,
    Monthly = 3,
    Quarterly = 4,
    Annually = 5
}
