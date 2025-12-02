using Core.Contracts.Common;
using Core.Contracts.Identity;

namespace IdentityService.Features.Auth;

public static class HierarchyScopeFactory
{
    public static HierarchyScope FromAssignment(Guid organizationId, UserAssignmentRecord? assignment)
    {
        if (assignment is null)
        {
            return HierarchyScope.Organization(organizationId);
        }

        return assignment.ScopeLevel switch
        {
            "Organization" => HierarchyScope.Organization(organizationId),
            "Facility" => HierarchyScope.Facility(organizationId, assignment.ScopeId),
            "Department" => HierarchyScope.Department(organizationId, assignment.ScopeId),
            "Unit" => HierarchyScope.Unit(organizationId, assignment.ScopeId),
            _ => HierarchyScope.Organization(organizationId)
        };
    }
}
