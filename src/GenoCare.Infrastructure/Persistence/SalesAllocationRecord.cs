namespace GenoCare.Infrastructure.Persistence;
public sealed class SalesAllocationRecord
{
    public Guid Id { get; set; }
    public Guid SalesLineId { get; set; }
    public Guid BatchId { get; set; }
    public int Quantity { get; set; }
}
