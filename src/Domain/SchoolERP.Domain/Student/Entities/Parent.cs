using SchoolERP.Domain.Common;
using StaffEntity = SchoolERP.Domain.Staff.Entities.Staff;

namespace SchoolERP.Domain.Student.Entities;

public class Parent : BranchEntity, IMustHaveTenant
{
    public Guid TenantId { get; set; }
    public long FamilyId { get; set; }
    public long? StaffId { get; set; }

    public string ParentType { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string? Occupation { get; set; }
    public bool IsPrimary { get; set; }

    // Navigation
    public Family Family { get; set; } = null!;
    public StaffEntity? Staff { get; set; }
}