namespace Core.Contracts.Identity;

public sealed record RoleRecord
{
    public Guid RoleId { get; init; }
    public Guid OrganizationId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string NormalizedName { get; init; } = string.Empty;
    public string ScopeLevel { get; init; } = string.Empty;
}
