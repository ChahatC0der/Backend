using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Commands.Registration.PatchRegistration;

public class PatchRegistrationCommandHandler : IRequestHandler<PatchRegistrationCommand, Result<RegistrationResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public PatchRegistrationCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<RegistrationResponse>> Handle(PatchRegistrationCommand command, CancellationToken ct)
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

        var now = DateTime.UtcNow;

        // Registration fields
        if (request.AcademicYearId.HasValue) reg.AcademicYearId = request.AcademicYearId.Value;
        if (request.ClassId.HasValue) reg.ClassId = request.ClassId.Value;
        if (request.SectionId.HasValue) reg.SectionId = request.SectionId.Value;
        request.Source.PatchIfProvided(v => reg.Source = v);
        reg.UpdatedAt = now;

        // Linked Student fields
        var s = reg.Student;
        request.FirstName.PatchIfProvided(v => s.FirstName = v);
        request.LastName.PatchIfProvided(v => s.LastName = v);
        if (request.DateOfBirth.HasValue) s.DateOfBirth = request.DateOfBirth.Value;
        if (request.GenderId.HasValue) s.GenderId = request.GenderId.Value;
        if (request.BloodGroupId.HasValue) s.BloodGroupId = request.BloodGroupId.Value;
        if (request.NationalityId.HasValue) s.NationalityId = request.NationalityId.Value;
        if (request.ReligionId.HasValue) s.ReligionId = request.ReligionId.Value;
        if (request.MotherTongueId.HasValue) s.MotherTongueId = request.MotherTongueId.Value;
        request.Birthplace.PatchIfProvided(v => s.Birthplace = v);
        request.AadharNumber.PatchIfProvided(v => s.AadharNumber = v);
        request.PersonalEmail.PatchIfProvided(v => s.PersonalEmail = v);
        request.PersonalMobile.PatchIfProvided(v => s.PersonalMobile = v);
        request.AlternateMobile.PatchIfProvided(v => s.AlternateMobile = v);
        request.PresentAddress.PatchIfProvided(v => s.PresentAddress = v);
        if (request.IsPermanentSame.HasValue)
            s.IsPermanentSame = request.IsPermanentSame.Value;

        if (s.IsPermanentSame)
            s.PermanentAddress = s.PresentAddress;
        else
            request.PermanentAddress.PatchIfProvided(v => s.PermanentAddress = v);
        request.PreviousSchool.PatchIfProvided(v => s.PreviousSchool = v);
        request.PreviousBoard.PatchIfProvided(v => s.PreviousBoard = v);
        if (request.PreviousPercentage.HasValue) s.PreviousPercentage = request.PreviousPercentage.Value;
        if (request.PreviousYearPassing.HasValue) s.PreviousYearPassing = request.PreviousYearPassing.Value;
        request.TransferCertificateUrl.PatchIfProvided(v => s.TransferCertificateUrl = v);
        request.MedicalConditions.PatchIfProvided(v => s.MedicalConditions = v);
        request.CustomFields.PatchIfProvided(v => s.CustomFields = v);
        s.UpdatedAt = now;

        return Result.Success(await ApplicantProfileBuilder.BuildRegistrationResponseAsync(_dbContext, reg, s, ct));
    }
}