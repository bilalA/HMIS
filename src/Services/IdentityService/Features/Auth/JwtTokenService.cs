using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Core.Contracts.Common;
using Core.Contracts.Identity;
using Core.Contracts.Security;
using Core.Infrastructure.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.Features.Auth;

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;
    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Value.SigningKey)),
        SecurityAlgorithms.HmacSha256);

    public TokenResponse CreateToken(UserRecord user, HierarchyScope scope, IEnumerable<string> roles)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(HierarchyClaimTypes.OrganizationId, scope.OrganizationId.ToString()),
            new(HierarchyClaimTypes.ScopeLevel, scope.ScopeLevel)
        };

        if (scope.FacilityId.HasValue)
        {
            claims.Add(new(HierarchyClaimTypes.FacilityId, scope.FacilityId.Value.ToString()));
        }

        if (scope.DepartmentId.HasValue)
        {
            claims.Add(new(HierarchyClaimTypes.DepartmentId, scope.DepartmentId.Value.ToString()));
        }

        if (scope.UnitId.HasValue)
        {
            claims.Add(new(HierarchyClaimTypes.UnitId, scope.UnitId.Value.ToString()));
        }

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: _credentials);

        var handler = new JwtSecurityTokenHandler();
        var serialized = handler.WriteToken(token);
        return new TokenResponse(serialized, expires);
    }
}
