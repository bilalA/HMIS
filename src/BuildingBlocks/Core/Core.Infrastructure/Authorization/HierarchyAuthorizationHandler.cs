using Microsoft.AspNetCore.Authorization;

namespace Core.Infrastructure.Authorization;

public sealed class HierarchyAuthorizationHandler : AuthorizationHandler<HierarchyRequirement>
{
    private static readonly string[] ScopeOrder =
    [
        "Organization",
        "Facility",
        "Department",
        "Unit"
    ];

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, HierarchyRequirement requirement)
    {
        var scopeClaim = context.User.FindFirst(HierarchyClaimTypes.ScopeLevel)?.Value;
        if (scopeClaim is null)
        {
            return Task.CompletedTask;
        }

        var userRank = Array.IndexOf(ScopeOrder, scopeClaim);
        var requiredRank = Array.IndexOf(ScopeOrder, requirement.MinimumScope);

        if (userRank >= 0 && requiredRank >= 0 && userRank <= requiredRank)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
