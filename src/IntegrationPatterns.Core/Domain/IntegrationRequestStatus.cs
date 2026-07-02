namespace IntegrationPatterns.Core.Domain;

public enum IntegrationRequestStatus
{
    Created = 1,
    ValidationFailed = 2,
    Submitted = 3,
    RetryScheduled = 4,
    Completed = 5,
    Failed = 6
}

