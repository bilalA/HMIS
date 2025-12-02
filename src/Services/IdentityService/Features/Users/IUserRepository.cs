using Core.Contracts.Identity;

namespace IdentityService.Features.Users;

public interface IUserRepository
{
    Task<UserRecord?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<UserRecord?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserAssignmentRecord>> GetAssignmentsAsync(Guid userId, CancellationToken cancellationToken);
    Task<Guid> CreateUserAsync(UserRecord user, CancellationToken cancellationToken);
    Task<Guid> CreateAssignmentAsync(UserAssignmentRecord assignment, CancellationToken cancellationToken);
}
