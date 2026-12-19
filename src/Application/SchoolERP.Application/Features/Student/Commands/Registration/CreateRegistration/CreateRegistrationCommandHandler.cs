using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AcademicYearEntity = SchoolERP.Domain.Academic.Entities.AcademicYear;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;
using EnquiryEntity = SchoolERP.Domain.Student.Enquiry.Entities.Enquiry;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Commands.Registration.CreateRegistration;

public class CreateRegistrationCommandHandler : IRequestHandler<CreateRegistrationCommand, Result<RegistrationResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;

    public CreateRegistrationCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
    }

    public async Task<Result<RegistrationResponse>> Handle(CreateRegistrationCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var ayErr = await _dbContext.EnsureEntityExistsAsync<AcademicYearEntity>(request.AcademicYearId, ct);
        if (ayErr != null) return ayErr;

        var classErr = await _dbContext.EnsureEntityExistsAsync<ClassEntity>(request.ClassId, ct);
        if (classErr != null) return classErr;

        if (request.SectionId.HasValue)
        {
            var secErr = await _dbContext.EnsureEntityExistsAsync<SectionEntity>(request.SectionId.Value, ct);
            if (secErr != null) return secErr;
        }

        EnquiryEntity? enquiry = null;
        if (request.EnquiryId.HasValue)
        {
            var enqRes = await _dbContext.GetEntityAsync<EnquiryEntity>(
                e => e.Id == request.EnquiryId.Value && e.BranchId == branchId.Value && !e.IsDeleted,
                "Enquiry", request.EnquiryId.Value.ToString(), ct);
            if (enqRes.IsFailure) return enqRes.Error!;
            enquiry = enqRes.Value;
        }

        // 1. Resolve/Create Family + Parents + Student (status = registered)
        var studentResult = await ApplicantProfileBuilder.CreateApplicantAsync(
            _dbContext,
            tenantId,
            branchId.Value,
            request.FamilyId,
            request.ForceCreateNewFamily,
            request.FirstName,
            request.LastName,
            request.DateOfBirth,
            request.Parents,
            ct,
            genderId: request.GenderId,
            bloodGroupId: request.BloodGroupId,
            nationalityId: request.NationalityId,
            religionId: request.ReligionId,
            motherTongueId: request.MotherTongueId,
            birthplace: request.Birthplace,
            aadharNumber: request.AadharNumber,
            personalEmail: request.PersonalEmail,
            personalMobile: request.PersonalMobile,
            alternateMobile: request.AlternateMobile,
            presentAddress: request.PresentAddress,
            permanentAddress: request.PermanentAddress,
            isPermanentSame: request.IsPermanentSame,
            previousSchool: request.PreviousSchool,
            previousBoard: request.PreviousBoard,
            previousPercentage: request.PreviousPercentage,
            previousYearPassing: request.PreviousYearPassing,
            transferCertificateUrl: request.TransferCertificateUrl,
            medicalConditions: request.MedicalConditions,
            customFields: request.CustomFields);

        if (studentResult.IsFailure) return studentResult.Error!;
        var student = studentResult.Value;

        // 2. Create Registration linked to Student
        var now = DateTime.UtcNow;
        var registration = new RegistrationEntity
        {
            TenantId = tenantId,
            BranchId = branchId.Value,
            AcademicYearId = request.AcademicYearId,
            EnquiryId = request.EnquiryId,
            Student = student,
            ClassId = request.ClassId,
            SectionId = request.SectionId,
            Source = request.Source?.Trim(),
            RegistrationNumber = await GenerateRegistrationNumberAsync(branchId.Value, ct),
            Status = "approved",
            CreatedAt = now,
            UpdatedAt = now,
        };

        _dbContext.Set<RegistrationEntity>().Add(registration);
        await _dbContext.SaveChangesAsync(ct);

        if (enquiry is not null)
        {
            enquiry.Status = "converted";
            enquiry.ConvertedToRegistrationId = registration.Id;
            enquiry.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(ct);
        }

        return Result.Success(await ApplicantProfileBuilder.BuildRegistrationResponseAsync(_dbContext, registration, student, ct));
    }

    private async Task<string> GenerateRegistrationNumberAsync(Guid branchId, CancellationToken ct)
    {
        var branchCode = await _dbContext.Set<SchoolERP.Domain.Tenants.Entities.Branch>()
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => b.Id == branchId)
            .Select(b => b.Code)
            .FirstOrDefaultAsync(ct) ?? "BR";

        var year = DateTime.UtcNow.Year;
        var count = await _dbContext.Set<RegistrationEntity>()
            .IgnoreQueryFilters()
            .Where(r => r.BranchId == branchId && r.CreatedAt.Year == year)
            .CountAsync(ct);

        return $"{branchCode}-REG-{year}-{(count + 1):D4}";
    }
}