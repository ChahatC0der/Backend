using SchoolERP.Application.Common.DTOs;

namespace SchoolERP.Application.Features.Student.DTOs;

// ==================== ADMISSION ====================

/// <summary>
/// Supports 3 paths:
/// 1. From Registration: RegistrationId != null (Student/Family already exist)
/// 2. From Enquiry (Direct): EnquiryId != null, RegistrationId == null (uses Mode A/B Family + creates Student)
/// 3. Direct Walk-in: Both null (uses Mode A/B Family + creates Student)
/// </summary>
public record CreateAdmissionRequest(
    long AcademicYearId,
    long ClassId,
    long SectionId,
    DateOnly AdmissionDate,
    long? RegistrationId = null,
    long? EnquiryId = null,
    string? RollNumber = null,
    DateOnly? JoiningDate = null,
    long? TransportRouteId = null,

    // Required only for Direct Walk-in / Direct from Enquiry (when RegistrationId == null)
    long? FamilyId = null,
    bool ForceCreateNewFamily = false,
    string? FirstName = null,
    string? LastName = null,
    DateOnly? DateOfBirth = null,
    List<RegistrationParentInput>? Parents = null,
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
    string? MedicalConditions = null,
    string? CustomFields = null
);

public record UpdateAdmissionRequest(
    long Id,
    long AcademicYearId,
    long ClassId,
    long SectionId,
    DateOnly AdmissionDate,
    string? RollNumber,
    DateOnly? JoiningDate,
    long? TransportRouteId
);

public record PatchAdmissionRequest(
    long Id,
    long? AcademicYearId = null,
    long? ClassId = null,
    long? SectionId = null,
    DateOnly? AdmissionDate = null,
    string? RollNumber = null,
    DateOnly? JoiningDate = null,
    long? TransportRouteId = null
);

public record EnrollNowRequest(
    long Id,
    string? RollNumber = null,
    DateOnly? JoiningDate = null
);

public record CollectAdmissionFeeRequest(
    long Id,
    decimal Amount,
    string PaymentMode,
    DateOnly PaymentDate
);

public record WaiveAdmissionFeeRequest(
    long Id,
    string Reason
);

public record CancelAdmissionRequest(
    long Id,
    string Reason
);

public record AdmissionResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long AcademicYearId,
    long? RegistrationId,
    long? EnquiryId,
    long StudentId,
    long? FamilyId,
    string? EnrollmentId,
    string StudentFirstName,
    string? StudentLastName,
    DateOnly DateOfBirth,
    long ClassId,
    string? ClassName,
    long SectionId,
    string? SectionName,
    DateOnly AdmissionDate,
    string? AdmissionNumber,
    string? RollNumber,
    DateOnly? JoiningDate,
    bool FirstFeePaid,
    decimal? FirstFeeAmount,
    DateOnly? FirstFeePaymentDate,
    string? FirstFeePaymentMode,
    long? TransportRouteId,
    DateTime? EnrolledAt,
    long? EnrolledBy,
    long? CreatedBy,
    string Status,
    List<RegistrationParentResponse> Parents,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record AdmissionLightResponse(
    long Id,
    long StudentId,
    string? AdmissionNumber,
    string StudentFullName,
    string? ParentPrimaryMobile,
    long ClassId,
    long SectionId,
    string Status,
    DateOnly AdmissionDate
);

public record GetAdmissionsRequest : PagedRequest
{
    public string? Status { get; init; }
    public long? ClassId { get; init; }
    public long? SectionId { get; init; }
    public long? AcademicYearId { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
}