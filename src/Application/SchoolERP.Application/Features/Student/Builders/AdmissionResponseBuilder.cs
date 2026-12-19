using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;

namespace SchoolERP.Application.Features.Student.Builders;

public static class AdmissionResponseBuilder
{
    public static async Task<AdmissionResponse> BuildAsync(
        IApplicationDbContext db,
        AdmissionEntity adm,
        StudentEntity student,
        CancellationToken ct)
    {
        var className = await db.Set<ClassEntity>().AsNoTracking()
            .Where(c => c.Id == adm.ClassId).Select(c => c.Name).FirstOrDefaultAsync(ct);

        var sectionName = await db.Set<SectionEntity>().AsNoTracking()
            .Where(s => s.Id == adm.SectionId).Select(s => s.Name).FirstOrDefaultAsync(ct);

        var parents = student.Family?.Parents
            .OrderByDescending(p => p.IsPrimary)
            .Select(p => new RegistrationParentResponse(
                p.Id, p.ParentType, p.FirstName, p.LastName,
                p.Mobile, p.Email, p.Occupation, p.IsPrimary, p.StaffId, student.Family.FamilyUserId
            )).ToList() ?? new List<RegistrationParentResponse>();

        return new AdmissionResponse(
            Id: adm.Id,
            TenantId: adm.TenantId,
            BranchId: adm.BranchId,
            AcademicYearId: adm.AcademicYearId,
            RegistrationId: adm.RegistrationId,
            EnquiryId: adm.EnquiryId,
            StudentId: adm.StudentId,
            FamilyId: student.FamilyId,
            EnrollmentId: student.EnrollmentId,
            StudentFirstName: student.FirstName,
            StudentLastName: student.LastName,
            DateOfBirth: student.DateOfBirth,
            ClassId: adm.ClassId,
            ClassName: className,
            SectionId: adm.SectionId,
            SectionName: sectionName,
            AdmissionDate: adm.AdmissionDate,
            AdmissionNumber: adm.AdmissionNumber,
            RollNumber: adm.RollNumber,
            JoiningDate: adm.JoiningDate,
            FirstFeePaid: adm.FirstFeePaid,
            FirstFeeAmount: adm.FirstFeeAmount,
            FirstFeePaymentDate: adm.FirstFeePaymentDate,
            FirstFeePaymentMode: adm.FirstFeePaymentMode,
            TransportRouteId: adm.TransportRouteId,
            EnrolledAt: adm.EnrolledAt,
            EnrolledBy: adm.EnrolledBy,
            CreatedBy: adm.CreatedBy,
            Status: adm.Status,
            Parents: parents,
            CreatedAt: adm.CreatedAt,
            UpdatedAt: adm.UpdatedAt
        );
    }
}