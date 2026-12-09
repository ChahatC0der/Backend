using SchoolERP.Domain.Common;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;

namespace SchoolERP.Domain.Student.Registration.Entities;

public class Registration : BranchEntity, IMustHaveTenant
{
    public Guid TenantId { get; set; }
    public long AcademicYearId { get; set; }
    public long? EnquiryId { get; set; }
    public long StudentId { get; set; }

    public string RegistrationNumber { get; set; } = string.Empty;

    // Academic Selection
    public long ClassId { get; set; }
    public long? SectionId { get; set; }

    // Additional
    public string? Source { get; set; }

    // Registration Fee
    public bool RegistrationFeePaid { get; set; }
    public decimal? RegistrationFeeAmount { get; set; }
    public DateOnly? RegistrationFeePaymentDate { get; set; }
    public string? RegistrationFeePaymentMode { get; set; }

    // Interview
    public DateTime? InterviewDate { get; set; }
    public string? InterviewMode { get; set; }
    public long? InterviewerId { get; set; }
    public string? InterviewResult { get; set; }
    public string? InterviewFeedback { get; set; }

    // Approval
    public DateTime? ApprovedAt { get; set; }
    public long? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }

    // Parent Account
    public long? ParentUserId { get; set; }

    // Status
    public string Status { get; set; } = "draft";

    // Navigation
    public StudentEntity Student { get; set; } = null!;
    public ICollection<RegistrationDocument> Documents { get; set; } = new List<RegistrationDocument>();
    public ICollection<RegistrationAuditLog> AuditLogs { get; set; } = new List<RegistrationAuditLog>();
}