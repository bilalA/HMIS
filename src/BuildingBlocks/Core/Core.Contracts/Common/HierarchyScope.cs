namespace Core.Contracts.Common;

public sealed record HierarchyScope(
    Guid OrganizationId,
    Guid? FacilityId,
    Guid? DepartmentId,
    Guid? UnitId,
    string ScopeLevel)
{
    public static HierarchyScope Organization(Guid organizationId) =>
        new(organizationId, null, null, null, "Organization");

    public static HierarchyScope Facility(Guid organizationId, Guid facilityId) =>
        new(organizationId, facilityId, null, null, "Facility");

    public static HierarchyScope Department(Guid organizationId, Guid departmentId, Guid? facilityId = null) =>
        new(organizationId, facilityId, departmentId, null, "Department");

    public static HierarchyScope Unit(Guid organizationId, Guid unitId, Guid? facilityId = null, Guid? departmentId = null) =>
        new(organizationId, facilityId, departmentId, unitId, "Unit");
}
