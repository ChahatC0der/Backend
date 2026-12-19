using SchoolERP.Application.Common.DTOs;

namespace SchoolERP.Application.Features.Student.DTOs;

// ==================== FAMILY ====================

public record CreateFamilyRequest(
    long? FamilyUserId = null
);

public record UpdateFamilyRequest(
    long Id,
    long? FamilyUserId
);

public record PatchFamilyRequest(
    long Id,
    long? FamilyUserId = null
);

public record LinkStudentToFamilyRequest(
    long FamilyId,
    long StudentId
);

public record UnlinkStudentFromFamilyRequest(
    long FamilyId,
    long StudentId
);

public record FamilyResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long? FamilyUserId,
    string? PrimaryParentName,
    string? PrimaryParentMobile,
    int StudentCount,
    int ParentCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record FamilyLightResponse(
    long Id,
    long? FamilyUserId,
    string? PrimaryParentName,
    string? PrimaryParentMobile,
    int StudentCount
);

public record GetFamiliesRequest : PagedRequest
{
    public bool? HasPortalAccount { get; init; }
}

// ==================== FAMILY LOOKUP ====================

public record FamilyLookupParentDto(
    long Id,
    string ParentType,
    string FullName,
    string? Mobile,
    string? Email,
    bool IsPrimary
);
public record FamilyDetailedResponse(
    long Id,
    Guid TenantId,
    Guid BranchId,
    long? FamilyUserId,
    string? PrimaryParentName,
    string? PrimaryParentMobile,
    List<ParentResponse> Parents,
    List<StudentLightResponse> Students,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record FamilyLookupStudentDto(
    long Id,
    string FullName,
    string? EnrollmentId,
    string Status
);

public record FamilyLookupResponse(
    long FamilyId,
    long? FamilyUserId,
    List<FamilyLookupParentDto> Parents,
    List<FamilyLookupStudentDto> Students
);