using IntegrationPatterns.Core.Domain;

namespace IntegrationPatterns.Core.Commands;

public sealed record CreateIntegrationRequestCommand(
    IntegrationRequestType? Type,
    string? SubjectReference,
    string? CorrelationId,
    IReadOnlyDictionary<string, string>? Payload);

