namespace Core.Contracts.Identity;

public sealed record UserRecord
{
    public Guid UserId { get; init; }
    public Guid OrganizationId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string NormalizedEmail { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}
