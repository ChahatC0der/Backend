using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;
using EnquiryEntity = SchoolERP.Domain.Student.Enquiry.Entities.Enquiry;
using StudentEnrollmentEntity = SchoolERP.Domain.Student.Entities.StudentEnrollment;

namespace SchoolERP.Application.Features.Student.Commands.Admission.EnrollNow;

public class EnrollNowCommandHandler : IRequestHandler<EnrollNowCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IEnrollmentIdGenerator _enrollmentIdGenerator;

    public EnrollNowCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService,
        ICurrentUserService currentUserService,
        IEnrollmentIdGenerator enrollmentIdGenerator)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
        _currentUserService = currentUserService;
        _enrollmentIdGenerator = enrollmentIdGenerator;
    }

    public async Task<Result<AdmissionResponse>> Handle(EnrollNowCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var adm = await _dbContext.Set<AdmissionEntity>()
            .Include(a => a.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(a => a.Id == req.Id && a.BranchId == branchId.Value && !a.IsDeleted, ct);

        if (adm is null) return Error.NotFound("Admission", req.Id.ToString());
        if (adm.Status == "enrolled") return Error.Conflict("Student is already enrolled.");
        if (adm.Status == "cancelled") return Error.Conflict("Cannot enroll a cancelled admission.");
        if (!adm.FirstFeePaid) return Error.Conflict("First admission fee must be paid or waived before enrollment.");

        var rollNumber = !string.IsNullOrWhiteSpace(req.RollNumber) ? req.RollNumber.Trim() : adm.RollNumber;
        if (!string.IsNullOrWhiteSpace(rollNumber))
        {
            var dupRoll = await _dbContext.EnsureUniqueAsync<StudentEnrollmentEntity>(
                e => e.BranchId == branchId.Value
                  && e.AcademicYearId == adm.AcademicYearId
                  && e.ClassId == adm.ClassId
                  && e.SectionId == adm.SectionId
                  && e.RollNumber == rollNumber
                  && e.IsCurrent,
                $"Roll number '{rollNumber}' is already assigned in this section.", ct);
            if (dupRoll != null) return dupRoll;
        }

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var student = adm.Student;

        // 1. Generate final EnrollmentId (adjust method name if your IEnrollmentIdGenerator signature differs)
        if (string.IsNullOrWhiteSpace(student.EnrollmentId))
            student.EnrollmentId = await _enrollmentIdGenerator.GenerateAsync(branchId.Value, ct);

        // 2. Promote Student: registered -> enrolled
        student.AdmissionDate = adm.AdmissionDate;
        student.RollNumber = rollNumber;
        student.Status = "enrolled";
        student.UpdatedAt = now;

        // 3. Close any previous current enrollment (safety guard for UQ_StudentEnrollments_StudentId_Current)
        var prevCurrent = await _dbContext.Set<StudentEnrollmentEntity>()
            .Where(e => e.StudentId == student.Id && e.IsCurrent)
            .ToListAsync(ct);

        foreach (var prev in prevCurrent)
        {
            prev.IsCurrent = false;
            prev.LeftAt = today;
        }

        // 4. Insert active StudentEnrollment
        _dbContext.Set<StudentEnrollmentEntity>().Add(new StudentEnrollmentEntity
        {
            TenantId = tenantId,
            BranchId = branchId.Value,
            StudentId = student.Id,
            AcademicYearId = adm.AcademicYearId,
            ClassId = adm.ClassId,
            SectionId = adm.SectionId,
            RollNumber = rollNumber,
            IsCurrent = true,
            EnrolledAt = req.JoiningDate ?? adm.JoiningDate ?? today,
            CreatedAt = now,
        });

        // 5. Mark Admission enrolled
        adm.RollNumber = rollNumber;
        if (req.JoiningDate.HasValue) adm.JoiningDate = req.JoiningDate.Value;
        adm.Status = "enrolled";
        adm.EnrolledAt = now;
        adm.EnrolledBy = _currentUserService.GetUserId();
        adm.UpdatedAt = now;

        // 6. Close source Enquiry if linked
        if (adm.EnquiryId.HasValue)
        {
            var enq = await _dbContext.Set<EnquiryEntity>()
                .FirstOrDefaultAsync(e => e.Id == adm.EnquiryId.Value && !e.IsDeleted, ct);
            if (enq is not null && enq.Status != "converted")
            {
                enq.Status = "converted";
                enq.UpdatedAt = now;
            }
        }

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, student, ct));
    }
}