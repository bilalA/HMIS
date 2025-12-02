namespace Core.Contracts.Clinical;

public sealed record OrderResultRecord
{
    public Guid OrderResultId { get; init; }
    public Guid OrderId { get; init; }
    public string ResultStatus { get; init; } = string.Empty;
    public DateTime ObservedAt { get; init; }
    public string Payload { get; init; } = string.Empty;
}
