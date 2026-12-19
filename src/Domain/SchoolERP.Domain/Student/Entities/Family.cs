using SchoolERP.Domain.Common;

namespace SchoolERP.Domain.Student.Entities;

public class Family : BranchEntity, IMustHaveTenant
{
    public Guid TenantId { get; set; }
    public long? FamilyUserId { get; set; }

    // Navigation
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<Parent> Parents { get; set; } = new List<Parent>();
}