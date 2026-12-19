using SchoolERP.Application.Common.DTOs;

namespace SchoolERP.Application.Features.Student.DTOs;

// ==================== SHARED PARENT INPUT/OUTPUT ====================

public record RegistrationParentInput(
    string ParentType,          // father, mother, guardian, other
    string FirstName,
    string? LastName = null,
    string? Mobile = null,
    string? Email = null,
    string? Occupation = null,
    bool IsPrimary = false,
    long? StaffId = null
);

public record RegistrationParentResponse(
    long Id,
    string ParentType,
    string FirstName,
    string? LastName,
    string? Mobile,
    string? Email,
    string? Occupation,
    bool IsPrimary,
    long? StaffId,
    long? UserId
);

// ==================== REGISTRATION ====================

public record CreateRegistrationRequest(
    long AcademicYearId,
    long ClassId,
    long? SectionId,
    long? EnquiryId,
    long? FamilyId,
    string FirstName,
    string? LastName,
    DateOnly DateOfBirth,
    List<RegistrationParentInput>? Parents = null,
    bool ForceCreateNewFamily = false,
    long? GenderId = null,
    long? BloodGroupId = null,
    long? NationalityId = null,
    long? ReligionId = null,
    long? MotherTongueId = null,
    string? Birthplace = null,
    string? AadharNumber = null,
    string? PersonalEmail = null,
    string? PersonalMobile = null,
    string? AlternateMobile = null,
    string? PresentAddress = null,
    string? PermanentAddress = null,
    bool IsPermanentSame = false,
    string? PreviousSchool = null,
    string? PreviousBoard = null,
    decimal? PreviousPercentage = null,
    int? PreviousYearPassing = null,
    string? TransferCertificateUrl = null,
    string? Source = null,
    string? MedicalConditions = null,
    string? CustomFields = null
);

public record UpdateRegistrationRequest(
    long Id,
    long AcademicYearId,
    long ClassId,
    long? SectionId,
    string FirstName,
    string? LastName,
    DateOnly DateOfBirth,
    long? GenderId,
    long? BloodGroupId,
    long? NationalityId,
    long? ReligionId,
    long? MotherTongueId,
    string? Birthplace,
    string? AadharNumber,
    string? PersonalEmail,
    string? PersonalMobile,
    string? AlternateMobile,
    string? PresentAddress,
    string? PermanentAddress,
    bool IsPermanentSame,
    string? PreviousSchool,
    string? PreviousBoard,
    decimal? PreviousPercentage,
    int? PreviousYearPassing,
    string? TransferCertificateUrl,
    string? Source,
    string? MedicalConditions,
    string? CustomFields
);

public record PatchRegistrationRequest(
    long Id,
    long? AcademicYearId = null,
    long? ClassId = null,
    long? SectionId = null,
    string? FirstName = null,
    string? LastName = null,
    DateOnly? DateOfBirth = null,
    long? GenderId = null,
    long? BloodGroupId = null,
    long? NationalityId = null,
    long? ReligionId = null,
    long? MotherTongueId = null,
    string? Birthplace = null,
    string? AadharNumber = null,
    string? PersonalEmail = null,
    string? PersonalMobile = null,
    string? AlternateMobile = null,
    string? PresentAddress = null,
    string? PermanentAddress = null,
    bool? IsPermanentSame = null,
    string? PreviousSchool = null,
    string? PreviousBoard = null,
    decimal? PreviousPercentage = null,
    int? PreviousYearPassing = null,
    string? TransferCertificateUrl = null,
    string? Source = null,
    string? MedicalConditions = null,
    string? CustomFields = null
);

public record RegistrationResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long AcademicYearId,
    long? EnquiryId,
    long StudentId,
    long? FamilyId,
    string RegistrationNumber,
    string FirstName,
    string? LastName,
    DateOnly DateOfBirth,
    long? GenderId,
    long? BloodGroupId,
    long? NationalityId,
    long? ReligionId,
    long? MotherTongueId,
    string? Birthplace,
    string? AadharNumber,
    string? PersonalEmail,
    string? PersonalMobile,
    string? AlternateMobile,
    string? PresentAddress,
    string? PermanentAddress,
    bool IsPermanentSame,
    long ClassId,
    string? ClassName,
    long? SectionId,
    string? SectionName,
    string? PreviousSchool,
    string? PreviousBoard,
    decimal? PreviousPercentage,
    int? PreviousYearPassing,
    string? TransferCertificateUrl,
    string? Source,
    string? MedicalConditions,
    string? CustomFields,
    bool RegistrationFeePaid,
    decimal? RegistrationFeeAmount,
    DateOnly? RegistrationFeePaymentDate,
    string? RegistrationFeePaymentMode,
    DateTime? InterviewDate,
    string? InterviewMode,
    long? InterviewerId,
    string? InterviewerName,
    string? InterviewResult,
    string? InterviewFeedback,
    DateTime? ApprovedAt,
    long? ApprovedBy,
    string? ApprovedByName,
    string? RejectionReason,
    long? ParentUserId,
    string Status,
    List<RegistrationParentResponse> Parents,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record RegistrationLightResponse(
    long Id,
    long StudentId,
    string RegistrationNumber,
    string StudentFullName,
    string? ParentPrimaryMobile,
    long ClassId,
    string Status,
    DateTime CreatedAt
);

// ==================== WORKFLOW REQUESTS ====================

public record SubmitRegistrationRequest(long Id);
public record StartRegistrationReviewRequest(long Id);

public record ScheduleInterviewRequest(
    long Id,
    DateTime InterviewDate,
    string InterviewMode,
    long InterviewerId
);

public record RecordInterviewResultRequest(
    long Id,
    string InterviewResult,
    string? InterviewFeedback = null
);

public record ApproveRegistrationRequest(long Id);

public record RejectRegistrationRequest(
    long Id,
    string RejectionReason
);

public record ConvertRegistrationToAdmissionRequest(
    long Id,
    long AcademicYearId,
    long ClassId,
    long SectionId
);

public record RecordRegistrationFeeRequest(
    long Id,
    decimal Amount,
    string PaymentMode,
    DateOnly PaymentDate
);

// ==================== REGISTRATION DOCUMENT ====================

public record CreateRegistrationDocumentRequest(
    long RegistrationId,
    string DocumentType,
    string? FileUrl = null,
    string? Description = null
);

public record UpdateRegistrationDocumentRequest(
    long Id,
    string DocumentType,
    string? FileUrl,
    string? Description,
    string Status,
    string? RejectionReason
);

public record PatchRegistrationDocumentRequest(
    long Id,
    string? DocumentType = null,
    string? FileUrl = null,
    string? Description = null,
    string? Status = null,
    string? RejectionReason = null
);

public record VerifyRegistrationDocumentRequest(
    long Id,
    bool Verified,
    string? RejectionReason = null
);

public record RegistrationDocumentResponse(
    long Id,
    long RegistrationId,
    string DocumentType,
    string? FileUrl,
    string? Description,
    string Status,
    string? RejectionReason,
    long? VerifiedBy,
    DateTime? VerifiedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record RegistrationDocumentLightResponse(
    long Id,
    string DocumentType,
    string Status,
    string? FileUrl
);

// ==================== QUERY REQUESTS ====================

public record GetRegistrationsRequest : PagedRequest
{
    public string? Status { get; init; }
    public long? ClassId { get; init; }
    public long? AcademicYearId { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
}