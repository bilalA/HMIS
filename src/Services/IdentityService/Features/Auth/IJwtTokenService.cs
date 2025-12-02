using Core.Contracts.Identity;
using Core.Contracts.Common;

namespace IdentityService.Features.Auth;

public interface IJwtTokenService
{
    TokenResponse CreateToken(UserRecord user, HierarchyScope scope, IEnumerable<string> roles);
}
