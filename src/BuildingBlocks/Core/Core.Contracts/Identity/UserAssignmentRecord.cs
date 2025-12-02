namespace Core.Contracts.Identity;

public sealed record UserAssignmentRecord
{
    public Guid AssignmentId { get; init; }
    public Guid UserId { get; init; }
    public Guid RoleId { get; init; }
    public string RoleName { get; init; } = string.Empty;
    public string ScopeLevel { get; init; } = string.Empty;
    public Guid ScopeId { get; init; }
    public bool IsPrimary { get; init; }
}
