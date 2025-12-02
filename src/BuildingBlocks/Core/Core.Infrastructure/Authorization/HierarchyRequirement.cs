using Microsoft.AspNetCore.Authorization;

namespace Core.Infrastructure.Authorization;

public sealed class HierarchyRequirement(string minimumScope) : IAuthorizationRequirement
{
    public string MinimumScope { get; } = minimumScope;
}
