namespace IntegrationPatterns.Core.Services;

public enum ServiceErrorType
{
    None = 0,
    NotFound = 1,
    Validation = 2,
    Conflict = 3,
    TransientFailure = 4,
    BusinessFailure = 5
}

