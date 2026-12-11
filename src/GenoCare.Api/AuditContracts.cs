namespace GenoCare.Api;

public sealed record AuditEvent(
    string EventId,
    string Action,
    string ClientOperationId,
    string Actor,
    DateTimeOffset OccurredAt,
    string Outcome);
