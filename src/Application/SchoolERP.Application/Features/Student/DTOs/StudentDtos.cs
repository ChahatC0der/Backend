using SchoolERP.Application.Common.DTOs;

namespace SchoolERP.Application.Features.Student.DTOs;

// ==================== STUDENT ====================

// 1) CreateStudentRequest: Status add kiya (default "registered"; agar direct admin create enrolled banata hai toh "enrolled" kar lena)
public record CreateStudentRequest(
    long? UserId,
    long? ParentUserId,
    long? FamilyId,
    string FirstName,
    string? LastName,
    DateOnly DateOfBirth,
    long? GenderId = null,
    long? BloodGroupId = null,
    long? NationalityId = null,
    long? ReligionId = null,
    long? MotherTongueId = null,
    string? Birthplace = null,
    string? AadharNumber = null,
    string? MedicalConditions = null,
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
    DateOnly? AdmissionDate = null,
    string? RollNumber = null,
    string? PhotoUrl = null,
    string? CustomFields = null,
    string Status = "registered"
);

public record UpdateStudentRequest(
    long Id,
    long? UserId,
    long? ParentUserId,
    long? FamilyId,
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
    string? MedicalConditions,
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
    DateOnly? AdmissionDate,
    string? RollNumber,
    string Status,
    string? PhotoUrl,
    string? CustomFields
);

public record PatchStudentRequest(
    long Id,
    long? UserId = null,
    long? ParentUserId = null,
    long? FamilyId = null,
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
    string? MedicalConditions = null,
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
    DateOnly? AdmissionDate = null,
    string? RollNumber = null,
    string? Status = null,
    string? PhotoUrl = null,
    string? CustomFields = null
);

public record StudentResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long? UserId,
    long? ParentUserId,
    long? FamilyId,
    string? FamilyName,
    string? EnrollmentId,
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
    string? MedicalConditions,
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
    DateOnly? AdmissionDate,
    string? RollNumber,
    string Status,
    string? PhotoUrl,
    string? CustomFields,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record StudentLightResponse(
    long Id,
    string? EnrollmentId,
    string FullName,
    string? PersonalMobile,
    string Status
);

public record GetStudentsRequest : PagedRequest
{
    public string? Status { get; init; }
    public long? FamilyId { get; init; }
    public string? Search { get; init; }
}

// ==================== PARENT ====================

public record CreateParentRequest(
    long FamilyId,
    string ParentType,
    string FirstName,
    string? LastName = null,
    string? Email = null,
    string? Mobile = null,
    string? Occupation = null,
    bool IsPrimary = false,
    long? StaffId = null
);

public record UpdateParentRequest(
    long Id,
    string ParentType,
    string FirstName,
    string? LastName,
    string? Email,
    string? Mobile,
    string? Occupation,
    bool IsPrimary,
    long? StaffId
);

public record PatchParentRequest(
    long Id,
    string? ParentType = null,
    string? FirstName = null,
    string? LastName = null,
    string? Email = null,
    string? Mobile = null,
    string? Occupation = null,
    bool? IsPrimary = null,
    long? StaffId = null
);

public record BulkUpdateParentRequest(
    List<long> Ids,
    string ParentType,
    string? Occupation,
    bool IsPrimary
);

public record BulkPatchParentRequest(
    List<long> Ids,
    string? ParentType = null,
    string? Occupation = null,
    bool? IsPrimary = null
);

public record BulkDeleteParentRequest(
    List<long> Ids
);

public record ParentResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long FamilyId,
    long? StaffId,
    string? StaffName,
    string ParentType,
    string FirstName,
    string? LastName,
    string? Email,
    string? Mobile,
    string? Occupation,
    bool IsPrimary,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record ParentLightResponse(
    long Id,
    long FamilyId,
    string ParentType,
    string FullName,
    string? Mobile,
    bool IsPrimary
);

// ==================== STUDENT ENROLLMENT ====================

public record CreateStudentEnrollmentRequest(
    long StudentId,
    long AcademicYearId,
    long ClassId,
    long SectionId,
    string? RollNumber,
    DateOnly EnrolledAt
);

public record UpdateStudentEnrollmentRequest(
    long Id,
    long AcademicYearId,
    long ClassId,
    long SectionId,
    string? RollNumber,
    bool IsCurrent,
    DateOnly EnrolledAt,
    DateOnly? LeftAt
);

public record PatchStudentEnrollmentRequest(
    long Id,
    long? AcademicYearId = null,
    long? ClassId = null,
    long? SectionId = null,
    string? RollNumber = null,
    bool? IsCurrent = null,
    DateOnly? EnrolledAt = null,
    DateOnly? LeftAt = null
);

public record StudentEnrollmentResponse(
    long Id,
    long StudentId,
    string? StudentName,
    long AcademicYearId,
    string? AcademicYearName,
    long ClassId,
    string? ClassName,
    long SectionId,
    string? SectionName,
    string? RollNumber,
    bool IsCurrent,
    DateOnly EnrolledAt,
    DateOnly? LeftAt,
    DateTime CreatedAt
);

public record StudentEnrollmentLightResponse(
    long Id,
    long StudentId,
    long ClassId,
    long SectionId,
    string? RollNumber,
    bool IsCurrent
);

// ==================== STUDENT DOCUMENT ====================

public record CreateStudentDocumentRequest(
    long StudentId,
    string DocumentType,
    string? FileUrl = null,
    string? Description = null
);

public record UpdateStudentDocumentRequest(
    long Id,
    long StudentId,
    string DocumentType,
    string? FileUrl,
    string? Description,
    bool Verified,
    long? UploadedBy = null
);

public record PatchStudentDocumentRequest(
    long Id,
    string? DocumentType = null,
    string? FileUrl = null,
    string? Description = null,
    bool? Verified = null,
    long? UploadedBy = null
);

public record StudentDocumentResponse(
    long Id,
    long StudentId,
    string DocumentType,
    string? FileUrl,
    string? Description,
    bool Verified,
    long? UploadedBy,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record StudentDocumentLightResponse(
    long Id,
    string DocumentType,
    bool Verified,
    string? FileUrl
);

// ==================== STUDENT BULK ====================

public record BulkUpdateStudentRequest(
    List<long> Ids,
    string Status,
    long? FamilyId = null,
    long? BloodGroupId = null,
    long? NationalityId = null
);

public record BulkPatchStudentRequest(
    List<long> Ids,
    string? Status = null,
    long? FamilyId = null,
    long? BloodGroupId = null,
    long? NationalityId = null
);

public record BulkDeleteStudentRequest(
    List<long> Ids
);

// ==================== STUDENT ENROLLMENT BULK ====================

public record BulkUpdateStudentEnrollmentRequest(
    List<long> Ids,
    long AcademicYearId,
    long ClassId,
    long SectionId,
    bool IsCurrent,
    string? RollNumber = null,
    DateOnly? LeftAt = null
);

public record BulkPatchStudentEnrollmentRequest(
    List<long> Ids,
    long? AcademicYearId = null,
    long? ClassId = null,
    long? SectionId = null,
    bool? IsCurrent = null,
    string? RollNumber = null,
    DateOnly? LeftAt = null
);

public record BulkDeleteStudentEnrollmentRequest(
    List<long> Ids
);

// ==================== STUDENT DOCUMENT BULK ====================

public record BulkUpdateStudentDocumentRequest(
    List<long> Ids,
    string DocumentType,
    bool Verified
);

public record BulkPatchStudentDocumentRequest(
    List<long> Ids,
    string? DocumentType = null,
    bool? Verified = null
);

public record BulkDeleteStudentDocumentRequest(
    List<long> Ids
);