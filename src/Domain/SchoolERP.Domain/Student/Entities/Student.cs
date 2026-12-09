using SchoolERP.Domain.Common;

namespace SchoolERP.Domain.Student.Entities;

public class Student : BranchEntity, IMustHaveTenant
{
    public Guid TenantId { get; set; }
    public long? UserId { get; set; }
    public long? ParentUserId { get; set; }
    public long? FamilyId { get; set; }

    public string? EnrollmentId { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public DateOnly DateOfBirth { get; set; }

    // Master Dropdown FKs (dbo.MasterItems)
    public long? GenderId { get; set; }
    public long? BloodGroupId { get; set; }
    public long? NationalityId { get; set; }
    public long? ReligionId { get; set; }
    public long? MotherTongueId { get; set; }

    // Profile & Medical
    public string? Birthplace { get; set; }
    public string? AadharNumber { get; set; }
    public string? MedicalConditions { get; set; }

    // Contact & Address
    public string? PersonalEmail { get; set; }
    public string? PersonalMobile { get; set; }
    public string? AlternateMobile { get; set; }
    public string? PresentAddress { get; set; }
    public string? PermanentAddress { get; set; }
    public bool IsPermanentSame { get; set; }

    // Previous Education
    public string? PreviousSchool { get; set; }
    public string? PreviousBoard { get; set; }
    public decimal? PreviousPercentage { get; set; }
    public int? PreviousYearPassing { get; set; }
    public string? TransferCertificateUrl { get; set; }

    // Academic & Status
    public DateOnly? AdmissionDate { get; set; }
    public string? RollNumber { get; set; }
    public string Status { get; set; } = "enrolled";

    public string? PhotoUrl { get; set; }
    public string? CustomFields { get; set; }

    // Navigation
    public Family? Family { get; set; }
    public ICollection<StudentEnrollment> Enrollments { get; set; } = new List<StudentEnrollment>();
    public ICollection<Parent> Parents { get; set; } = new List<Parent>();
    public ICollection<StudentDocument> Documents { get; set; } = new List<StudentDocument>();
}