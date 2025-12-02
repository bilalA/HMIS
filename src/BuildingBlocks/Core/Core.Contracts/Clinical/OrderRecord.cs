namespace Core.Contracts.Clinical;

public sealed record OrderRecord
{
    public Guid OrderId { get; init; }
    public Guid EncounterId { get; init; }
    public Guid OrderedBy { get; init; }
    public string OrderType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime OrderedAt { get; init; }
    public string? Details { get; init; }
}
