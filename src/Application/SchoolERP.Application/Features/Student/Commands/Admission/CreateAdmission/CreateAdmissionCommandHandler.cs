using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AcademicYearEntity = SchoolERP.Domain.Academic.Entities.AcademicYear;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using EnquiryEntity = SchoolERP.Domain.Student.Enquiry.Entities.Enquiry;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;

namespace SchoolERP.Application.Features.Student.Commands.Admission.CreateAdmission;

public class CreateAdmissionCommandHandler : IRequestHandler<CreateAdmissionCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;
    private readonly ICurrentUserService _currentUserService;

    public CreateAdmissionCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<AdmissionResponse>> Handle(CreateAdmissionCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var ayErr = await _dbContext.EnsureEntityExistsAsync<AcademicYearEntity>(req.AcademicYearId, ct);
        if (ayErr != null) return ayErr;

        var classErr = await _dbContext.EnsureEntityExistsAsync<ClassEntity>(req.ClassId, ct);
        if (classErr != null) return classErr;

        var secErr = await _dbContext.EnsureEntityExistsAsync<SectionEntity>(req.SectionId, ct);
        if (secErr != null) return secErr;

        StudentEntity student;
        long? enquiryId = req.EnquiryId;

        if (req.RegistrationId.HasValue)
        {
            // PATH 1: From Approved Registration
            var dupErr = await _dbContext.EnsureUniqueAsync<AdmissionEntity>(
                a => a.RegistrationId == req.RegistrationId.Value && !a.IsDeleted,
                "An admission already exists for this registration.", ct);
            if (dupErr != null) return dupErr;

            var reg = await _dbContext.Set<RegistrationEntity>()
                .Include(r => r.Student)
                    .ThenInclude(s => s.Family)
                        .ThenInclude(f => f!.Parents)
                .FirstOrDefaultAsync(r => r.Id == req.RegistrationId.Value && r.BranchId == branchId.Value && !r.IsDeleted, ct);

            if (reg is null) return Error.NotFound("Registration", req.RegistrationId.Value.ToString());
            if (reg.Status != "approved")
                return Error.Conflict($"Cannot create admission from registration in '{reg.Status}' status. Must be approved.");

            student = reg.Student;
            enquiryId ??= reg.EnquiryId;
            reg.Status = "converted";
            reg.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            // PATH 2 & 3: Direct from Enquiry OR Direct Walk-in
            if (req.EnquiryId.HasValue)
            {
                var dupEnq = await _dbContext.EnsureUniqueAsync<AdmissionEntity>(
                    a => a.EnquiryId == req.EnquiryId.Value && !a.IsDeleted,
                    "An admission already exists for this enquiry.", ct);
                if (dupEnq != null) return dupEnq;

                var enqErr = await _dbContext.EnsureEntityExistsAsync<EnquiryEntity>(req.EnquiryId.Value, ct);
                if (enqErr != null) return enqErr;
            }

            if (string.IsNullOrWhiteSpace(req.FirstName) || !req.DateOfBirth.HasValue)
                return Error.Validation("FirstName and DateOfBirth are required for direct admission.");

            var studentResult = await ApplicantProfileBuilder.CreateApplicantAsync(
                _dbContext, tenantId, branchId.Value,
                req.FamilyId, req.ForceCreateNewFamily,
                req.FirstName, req.LastName, req.DateOfBirth.Value, req.Parents, ct,
                genderId: req.GenderId,
                bloodGroupId: req.BloodGroupId,
                nationalityId: req.NationalityId,
                religionId: req.ReligionId,
                motherTongueId: req.MotherTongueId,
                birthplace: req.Birthplace,
                aadharNumber: req.AadharNumber,
                personalEmail: req.PersonalEmail,
                personalMobile: req.PersonalMobile,
                alternateMobile: req.AlternateMobile,
                presentAddress: req.PresentAddress,
                permanentAddress: req.PermanentAddress,
                isPermanentSame: req.IsPermanentSame,
                previousSchool: req.PreviousSchool,
                previousBoard: req.PreviousBoard,
                previousPercentage: req.PreviousPercentage,
                previousYearPassing: req.PreviousYearPassing,
                transferCertificateUrl: req.TransferCertificateUrl,
                medicalConditions: req.MedicalConditions,
                customFields: req.CustomFields);

            if (studentResult.IsFailure) return studentResult.Error!;
            student = studentResult.Value;
        }

        var now = DateTime.UtcNow;
        var admission = new AdmissionEntity
        {
            TenantId = tenantId,
            BranchId = branchId.Value,
            AcademicYearId = req.AcademicYearId,
            RegistrationId = req.RegistrationId,
            EnquiryId = enquiryId,
            Student = student,
            ClassId = req.ClassId,
            SectionId = req.SectionId,
            AdmissionDate = req.AdmissionDate,
            AdmissionNumber = await GenerateAdmissionNumberAsync(branchId.Value, ct),
            RollNumber = req.RollNumber?.Trim(),
            JoiningDate = req.JoiningDate,
            TransportRouteId = req.TransportRouteId,
            CreatedBy = _currentUserService.GetUserId(),
            Status = "in_progress",
            CreatedAt = now,
            UpdatedAt = now,
        };

        _dbContext.Set<AdmissionEntity>().Add(admission);
        await _dbContext.SaveChangesAsync(ct);

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, admission, student, ct));
    }

    private async Task<string> GenerateAdmissionNumberAsync(Guid branchId, CancellationToken ct)
    {
        var branchCode = await _dbContext.Set<SchoolERP.Domain.Tenants.Entities.Branch>()
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => b.Id == branchId)
            .Select(b => b.Code)
            .FirstOrDefaultAsync(ct) ?? "BR";

        var year = DateTime.UtcNow.Year;
        var count = await _dbContext.Set<AdmissionEntity>()
            .IgnoreQueryFilters()
            .Where(a => a.BranchId == branchId && a.CreatedAt.Year == year)
            .CountAsync(ct);

        return $"{branchCode}-ADM-{year}-{(count + 1):D4}";
    }
}