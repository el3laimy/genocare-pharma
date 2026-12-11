namespace GenoCare.Api;

public sealed record PickTask(string TaskId, string DraftOperationId, IReadOnlyList<PickTaskLine> Lines, string Status);
public sealed record PickTaskLine(string ProductId, int RequestedQuantity, int PickedQuantity, string Status);
public sealed record PickScanEvent(string ProductId, int Quantity, string Mode);
