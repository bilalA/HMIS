using Core.Contracts.Identity;
using Core.Infrastructure.Data;
using Dapper;

namespace IdentityService.Features.Users;

public sealed class UserRepository(ISqlConnectionFactory connectionFactory) : IUserRepository
{
    private readonly ISqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<UserRecord?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT UserId,
                   OrganizationId,
                   DisplayName,
                   Email,
                   NormalizedEmail,
                   PasswordHash,
                   IsActive,
                   CreatedAt
            FROM Core.Users
            WHERE NormalizedEmail = @NormalizedEmail
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<UserRecord>(sql, new { NormalizedEmail = normalizedEmail });
    }

    public async Task<UserRecord?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT UserId,
                   OrganizationId,
                   DisplayName,
                   Email,
                   NormalizedEmail,
                   PasswordHash,
                   IsActive,
                   CreatedAt
            FROM Core.Users
            WHERE UserId = @UserId
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<UserRecord>(sql, new { UserId = userId });
    }

    public async Task<IReadOnlyList<UserAssignmentRecord>> GetAssignmentsAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT ua.AssignmentId,
                   ua.UserId,
                   ua.RoleId,
                   r.Name AS RoleName,
                   ua.ScopeLevel,
                   ua.ScopeId,
                   ua.IsPrimary
            FROM Core.UserAssignments ua
            JOIN Core.Roles r ON r.RoleId = ua.RoleId
            WHERE ua.UserId = @UserId
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var assignments = await connection.QueryAsync<UserAssignmentRecord>(sql, new { UserId = userId });
        return assignments.ToList();
    }

    public async Task<Guid> CreateUserAsync(UserRecord user, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO Core.Users
            (OrganizationId, DisplayName, Email, NormalizedEmail, PasswordHash, IsActive)
            OUTPUT INSERTED.UserId
            VALUES (@OrganizationId, @DisplayName, @Email, @NormalizedEmail, @PasswordHash, @IsActive)
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<Guid>(sql, user);
    }

    public async Task<Guid> CreateAssignmentAsync(UserAssignmentRecord assignment, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO Core.UserAssignments
            (UserId, RoleId, ScopeLevel, ScopeId, IsPrimary)
            OUTPUT INSERTED.AssignmentId
            VALUES (@UserId, @RoleId, @ScopeLevel, @ScopeId, @IsPrimary)
        """;

        using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<Guid>(sql, assignment);
    }
}
