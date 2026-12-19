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
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Commands.Registration.UpdateRegistration;

public class UpdateRegistrationCommandHandler : IRequestHandler<UpdateRegistrationCommand, Result<RegistrationResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public UpdateRegistrationCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<RegistrationResponse>> Handle(UpdateRegistrationCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var reg = await _dbContext.Set<RegistrationEntity>()
            .Include(r => r.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(r => r.Id == request.Id && r.BranchId == branchId.Value && !r.IsDeleted, ct);

        if (reg is null) return Error.NotFound("Registration", request.Id.ToString());
        // TODO Phase 2: revert to ("draft" or "submitted")
        if (reg.Status is not ("submitted" or "approved"))
            return Error.Conflict($"Cannot edit registration in '{reg.Status}' status.");

        var ayErr = await _dbContext.EnsureEntityExistsAsync<AcademicYearEntity>(request.AcademicYearId, ct);
        if (ayErr != null) return ayErr;

        var classErr = await _dbContext.EnsureEntityExistsAsync<ClassEntity>(request.ClassId, ct);
        if (classErr != null) return classErr;

        if (request.SectionId.HasValue)
        {
            var secErr = await _dbContext.EnsureEntityExistsAsync<SectionEntity>(request.SectionId.Value, ct);
            if (secErr != null) return secErr;
        }

        var now = DateTime.UtcNow;

        // Registration fields
        reg.AcademicYearId = request.AcademicYearId;
        reg.ClassId = request.ClassId;
        reg.SectionId = request.SectionId;
        reg.Source = request.Source?.Trim();
        reg.UpdatedAt = now;

        // Linked Student fields
        var s = reg.Student;
        s.FirstName = request.FirstName.Trim();
        s.LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim();
        s.DateOfBirth = request.DateOfBirth;
        s.GenderId = request.GenderId;
        s.BloodGroupId = request.BloodGroupId;
        s.NationalityId = request.NationalityId;
        s.ReligionId = request.ReligionId;
        s.MotherTongueId = request.MotherTongueId;
        s.Birthplace = request.Birthplace?.Trim();
        s.AadharNumber = request.AadharNumber?.Trim();
        s.PersonalEmail = request.PersonalEmail?.Trim();
        s.PersonalMobile = request.PersonalMobile?.Trim();
        s.AlternateMobile = request.AlternateMobile?.Trim();
        s.PresentAddress = request.PresentAddress?.Trim();
        s.IsPermanentSame = request.IsPermanentSame;
        s.PermanentAddress = request.IsPermanentSame ? request.PresentAddress?.Trim() : request.PermanentAddress?.Trim();
        s.PreviousSchool = request.PreviousSchool?.Trim();
        s.PreviousBoard = request.PreviousBoard?.Trim();
        s.PreviousPercentage = request.PreviousPercentage;
        s.PreviousYearPassing = request.PreviousYearPassing;
        s.TransferCertificateUrl = request.TransferCertificateUrl?.Trim();
        s.MedicalConditions = request.MedicalConditions?.Trim();
        s.CustomFields = request.CustomFields;
        s.UpdatedAt = now;

        return Result.Success(await ApplicantProfileBuilder.BuildRegistrationResponseAsync(_dbContext, reg, s, ct));
    }
}