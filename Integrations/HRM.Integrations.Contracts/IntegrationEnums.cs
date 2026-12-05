namespace HRM.Integrations.Contracts;

public enum IntegrationEnvironmentType
{
    Development = 1,
    Test = 2,
    Staging = 3,
    Production = 4
}

public enum IntegrationDirection
{
    Outbound = 1,
    Inbound = 2,
    Bidirectional = 3
}

public enum IntegrationAuthType
{
    OAuth2ClientCredentials = 1,
    MutualTls = 2,
    ClientCertificate = 3,
    BasicAuthLegacy = 4,
    SshKey = 5,
    ApiKey = 6
}

public enum IntegrationJobStatus
{
    Queued = 1,
    Processing = 2,
    Succeeded = 3,
    PartiallyFailed = 4,
    Failed = 5,
    AwaitingVerification = 6,
    Cancelled = 7,
    DeadLettered = 8
}

public enum IntegrationFailureCategory
{
    None = 0,
    Authentication = 1,
    Connection = 2,
    RateLimit = 3,
    Mapping = 4,
    Validation = 5,
    BusinessRule = 6,
    SapProcessing = 7,
    UncertainOutcome = 8,
    Permanent = 9
}

public enum PayrollIntegrationStatus
{
    NOT_REQUIRED = 0,
    NOT_CONFIGURED = 1,
    PENDING_VALIDATION = 2,
    VALIDATION_FAILED = 3,
    READY_FOR_APPROVAL = 4,
    APPROVED = 5,
    QUEUED = 6,
    PROCESSING = 7,
    SUBMITTED = 8,
    AWAITING_CONFIRMATION = 9,
    PARTIALLY_POSTED = 10,
    POSTED = 11,
    RECONCILIATION_REQUIRED = 12,
    RECONCILED = 13,
    FAILED = 14,
    REVERSED = 15,
    CANCELLED = 16
}

public enum ReconciliationClassification
{
    MATCHED = 1,
    MISSING_IN_TARGET = 2,
    MISSING_IN_SOURCE = 3,
    AMOUNT_MISMATCH = 4,
    REFERENCE_MISMATCH = 5,
    CURRENCY_MISMATCH = 6,
    PERIOD_MISMATCH = 7,
    DUPLICATE_DOCUMENT = 8,
    PENDING_CONFIRMATION = 9,
    REQUIRES_REVIEW = 10
}

public enum MappingTransformationType
{
    Direct = 1,
    Trim = 2,
    Uppercase = 3,
    Lowercase = 4,
    DateFormat = 5,
    NumericRound = 6,
    CodeLookup = 7,
    Concatenate = 8,
    ConditionalDefault = 9,
    StaticDefault = 10
}
