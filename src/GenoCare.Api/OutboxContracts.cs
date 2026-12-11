namespace GenoCare.Api;

public sealed record OutboxOperation(string ClientOperationId, string Kind, string Payload, DateTimeOffset CreatedAt, string Status);
