using Mapster;
using MediatR;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;
using UserEntity = SchoolERP.Domain.Rbac.Entities.User;

namespace SchoolERP.Application.Features.Student.Commands.Student.PatchStudent;

public class PatchStudentCommandHandler : IRequestHandler<PatchStudentCommand, Result<StudentResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public PatchStudentCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<StudentResponse>> Handle(PatchStudentCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var branchId = _branchService.GetBranchId() ?? Guid.Empty;

        var entityResult = await _dbContext.GetEntityAsync<StudentEntity>(
            s => s.Id == request.Id && s.BranchId == branchId && !s.IsDeleted,
            "Student", request.Id.ToString(), cancellationToken);
        if (entityResult.IsFailure) return entityResult.Error;

        var student = entityResult.Value;

        if (request.UserId.HasValue)
        {
            var userExists = await _dbContext.EnsureEntityExistsAsync<UserEntity>(request.UserId.Value, cancellationToken);
            if (userExists != null) return Error.NotFound("User", request.UserId.Value.ToString());
            student.UserId = request.UserId;
        }

        // PatchStudentCommandHandler.cs (field assignments)
        if (request.ParentUserId.HasValue) student.ParentUserId = request.ParentUserId.Value;
        if (request.FamilyId.HasValue) student.FamilyId = request.FamilyId.Value;
        request.FirstName.PatchIfProvided(v => student.FirstName = v);
        request.LastName.PatchIfProvided(v => student.LastName = v);
        if (request.DateOfBirth.HasValue) student.DateOfBirth = request.DateOfBirth.Value;
        if (request.GenderId.HasValue) student.GenderId = request.GenderId.Value;
        if (request.BloodGroupId.HasValue) student.BloodGroupId = request.BloodGroupId.Value;
        if (request.NationalityId.HasValue) student.NationalityId = request.NationalityId.Value;
        if (request.ReligionId.HasValue) student.ReligionId = request.ReligionId.Value;
        if (request.MotherTongueId.HasValue) student.MotherTongueId = request.MotherTongueId.Value;
        request.Birthplace.PatchIfProvided(v => student.Birthplace = v);
        request.AadharNumber.PatchIfProvided(v => student.AadharNumber = v);
        request.MedicalConditions.PatchIfProvided(v => student.MedicalConditions = v);
        request.PersonalEmail.PatchIfProvided(v => student.PersonalEmail = v);
        request.PersonalMobile.PatchIfProvided(v => student.PersonalMobile = v);
        request.AlternateMobile.PatchIfProvided(v => student.AlternateMobile = v);
        request.PresentAddress.PatchIfProvided(v => student.PresentAddress = v);
        request.PermanentAddress.PatchIfProvided(v => student.PermanentAddress = v);
        if (request.IsPermanentSame.HasValue) student.IsPermanentSame = request.IsPermanentSame.Value;
        request.PreviousSchool.PatchIfProvided(v => student.PreviousSchool = v);
        request.PreviousBoard.PatchIfProvided(v => student.PreviousBoard = v);
        if (request.PreviousPercentage.HasValue) student.PreviousPercentage = request.PreviousPercentage.Value;
        if (request.PreviousYearPassing.HasValue) student.PreviousYearPassing = request.PreviousYearPassing.Value;
        request.TransferCertificateUrl.PatchIfProvided(v => student.TransferCertificateUrl = v);
        if (request.AdmissionDate.HasValue) student.AdmissionDate = request.AdmissionDate.Value;
        request.RollNumber.PatchIfProvided(v => student.RollNumber = v);
        request.Status.PatchIfProvided(v => student.Status = v);
        request.PhotoUrl.PatchIfProvided(v => student.PhotoUrl = v);
        request.CustomFields.PatchIfProvided(v => student.CustomFields = v);
        student.UpdatedAt = DateTime.UtcNow;

        return Result.Success(student.Adapt<StudentResponse>());
    }
}
