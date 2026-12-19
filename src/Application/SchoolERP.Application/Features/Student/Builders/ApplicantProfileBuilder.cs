using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;
using UserEntity = SchoolERP.Domain.Rbac.Entities.User;

namespace SchoolERP.Application.Features.Student.Builders;

public static class ApplicantProfileBuilder
{
    public static async Task<Result<StudentEntity>> CreateApplicantAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid branchId,
        long? explicitFamilyId,
        bool forceCreateNewFamily,
        string firstName,
        string? lastName,
        DateOnly dateOfBirth,
        List<RegistrationParentInput>? parentsInput,
        CancellationToken ct,
        long? genderId = null,
        long? bloodGroupId = null,
        long? nationalityId = null,
        long? religionId = null,
        long? motherTongueId = null,
        string? birthplace = null,
        string? aadharNumber = null,
        string? personalEmail = null,
        string? personalMobile = null,
        string? alternateMobile = null,
        string? presentAddress = null,
        string? permanentAddress = null,
        bool isPermanentSame = false,
        string? previousSchool = null,
        string? previousBoard = null,
        decimal? previousPercentage = null,
        int? previousYearPassing = null,
        string? transferCertificateUrl = null,
        string? medicalConditions = null,
        string? customFields = null)
    {
        var familyResult = await FamilyResolver.ResolveOrCreateAsync(
            db, tenantId, branchId, explicitFamilyId, parentsInput, forceCreateNewFamily, ct);

        if (familyResult.IsFailure)
            return familyResult.Error!;

        var now = DateTime.UtcNow;
        var student = new StudentEntity
        {
            TenantId = tenantId,
            BranchId = branchId,
            Family = familyResult.Value,
            EnrollmentId = null,
            AdmissionDate = null,
            FirstName = firstName.Trim(),
            LastName = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim(),
            DateOfBirth = dateOfBirth,
            GenderId = genderId,
            BloodGroupId = bloodGroupId,
            NationalityId = nationalityId,
            ReligionId = religionId,
            MotherTongueId = motherTongueId,
            Birthplace = birthplace?.Trim(),
            AadharNumber = aadharNumber?.Trim(),
            PersonalEmail = personalEmail?.Trim(),
            PersonalMobile = personalMobile?.Trim(),
            AlternateMobile = alternateMobile?.Trim(),
            PresentAddress = presentAddress?.Trim(),
            PermanentAddress = isPermanentSame ? presentAddress?.Trim() : permanentAddress?.Trim(),
            IsPermanentSame = isPermanentSame,
            PreviousSchool = previousSchool?.Trim(),
            PreviousBoard = previousBoard?.Trim(),
            PreviousPercentage = previousPercentage,
            PreviousYearPassing = previousYearPassing,
            TransferCertificateUrl = transferCertificateUrl?.Trim(),
            MedicalConditions = medicalConditions?.Trim(),
            CustomFields = customFields,
            Status = "registered",
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Set<StudentEntity>().Add(student);
        return Result.Success(student);
    }

    public static async Task<RegistrationResponse> BuildRegistrationResponseAsync(
        IApplicationDbContext db,
        RegistrationEntity reg,
        StudentEntity student,
        CancellationToken ct)
    {
        var className = await db.Set<ClassEntity>().AsNoTracking()
            .Where(c => c.Id == reg.ClassId).Select(c => c.Name).FirstOrDefaultAsync(ct);

        string? sectionName = null;
        if (reg.SectionId.HasValue)
            sectionName = await db.Set<SectionEntity>().AsNoTracking()
                .Where(s => s.Id == reg.SectionId.Value).Select(s => s.Name).FirstOrDefaultAsync(ct);

        string? interviewerName = null;
        if (reg.InterviewerId.HasValue)
            interviewerName = await db.Set<UserEntity>().AsNoTracking()
                .Where(u => u.Id == reg.InterviewerId.Value).Select(u => u.Name).FirstOrDefaultAsync(ct);

        string? approvedByName = null;
        if (reg.ApprovedBy.HasValue)
            approvedByName = await db.Set<UserEntity>().AsNoTracking()
                .Where(u => u.Id == reg.ApprovedBy.Value).Select(u => u.Name).FirstOrDefaultAsync(ct);

        var parents = student.Family?.Parents
            .OrderByDescending(p => p.IsPrimary)
            .Select(p => new RegistrationParentResponse(
                p.Id, p.ParentType, p.FirstName, p.LastName,
                p.Mobile, p.Email, p.Occupation, p.IsPrimary, p.StaffId, student.Family.FamilyUserId
            )).ToList() ?? new List<RegistrationParentResponse>();

        return new RegistrationResponse(
            Id: reg.Id,
            TenantId: reg.TenantId,
            BranchId: reg.BranchId,
            AcademicYearId: reg.AcademicYearId,
            EnquiryId: reg.EnquiryId,
            StudentId: reg.StudentId,
            FamilyId: student.FamilyId,
            RegistrationNumber: reg.RegistrationNumber,
            FirstName: student.FirstName,
            LastName: student.LastName,
            DateOfBirth: student.DateOfBirth,
            GenderId: student.GenderId,
            BloodGroupId: student.BloodGroupId,
            NationalityId: student.NationalityId,
            ReligionId: student.ReligionId,
            MotherTongueId: student.MotherTongueId,
            Birthplace: student.Birthplace,
            AadharNumber: student.AadharNumber,
            PersonalEmail: student.PersonalEmail,
            PersonalMobile: student.PersonalMobile,
            AlternateMobile: student.AlternateMobile,
            PresentAddress: student.PresentAddress,
            PermanentAddress: student.PermanentAddress,
            IsPermanentSame: student.IsPermanentSame,
            ClassId: reg.ClassId,
            ClassName: className,
            SectionId: reg.SectionId,
            SectionName: sectionName,
            PreviousSchool: student.PreviousSchool,
            PreviousBoard: student.PreviousBoard,
            PreviousPercentage: student.PreviousPercentage,
            PreviousYearPassing: student.PreviousYearPassing,
            TransferCertificateUrl: student.TransferCertificateUrl,
            Source: reg.Source,
            MedicalConditions: student.MedicalConditions,
            CustomFields: student.CustomFields,
            RegistrationFeePaid: reg.RegistrationFeePaid,
            RegistrationFeeAmount: reg.RegistrationFeeAmount,
            RegistrationFeePaymentDate: reg.RegistrationFeePaymentDate,
            RegistrationFeePaymentMode: reg.RegistrationFeePaymentMode,
            InterviewDate: reg.InterviewDate,
            InterviewMode: reg.InterviewMode,
            InterviewerId: reg.InterviewerId,
            InterviewerName: interviewerName,
            InterviewResult: reg.InterviewResult,
            InterviewFeedback: reg.InterviewFeedback,
            ApprovedAt: reg.ApprovedAt,
            ApprovedBy: reg.ApprovedBy,
            ApprovedByName: approvedByName,
            RejectionReason: reg.RejectionReason,
            ParentUserId: reg.ParentUserId,
            Status: reg.Status,
            Parents: parents,
            CreatedAt: reg.CreatedAt,
            UpdatedAt: reg.UpdatedAt
        );
    }
}