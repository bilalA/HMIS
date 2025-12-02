namespace IdentityService.Features.Users;

public sealed record CreateUserRequest(
    Guid OrganizationId,
    string DisplayName,
    string Email,
    string Password,
    Guid RoleId,
    string ScopeLevel,
    Guid ScopeId,
    bool IsPrimaryAssignment);
