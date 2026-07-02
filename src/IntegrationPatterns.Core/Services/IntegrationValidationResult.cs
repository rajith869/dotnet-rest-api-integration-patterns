namespace IntegrationPatterns.Core.Services;

public sealed class IntegrationValidationResult
{
    private IntegrationValidationResult(IReadOnlyDictionary<string, string[]> errors)
    {
        Errors = errors;
    }

    public bool IsValid => Errors.Count == 0;

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public static IntegrationValidationResult Success() =>
        new(new Dictionary<string, string[]>());

    public static IntegrationValidationResult Failure(IReadOnlyDictionary<string, string[]> errors) =>
        new(errors);
}

