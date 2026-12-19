using Mapster;
using MediatR;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;
using UserEntity = SchoolERP.Domain.Rbac.Entities.User;

namespace SchoolERP.Application.Features.Student.Commands.Student.UpdateStudent;

public class UpdateStudentCommandHandler : IRequestHandler<UpdateStudentCommand, Result<StudentResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public UpdateStudentCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<StudentResponse>> Handle(UpdateStudentCommand command, CancellationToken cancellationToken)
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
        }

        // UpdateStudentCommandHandler.cs (field assignments)
        student.UserId = request.UserId;
        student.ParentUserId = request.ParentUserId;
        student.FamilyId = request.FamilyId;
        student.FirstName = request.FirstName.Trim();
        student.LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim();
        student.DateOfBirth = request.DateOfBirth;
        student.GenderId = request.GenderId;
        student.BloodGroupId = request.BloodGroupId;
        student.NationalityId = request.NationalityId;
        student.ReligionId = request.ReligionId;
        student.MotherTongueId = request.MotherTongueId;
        student.Birthplace = request.Birthplace?.Trim();
        student.AadharNumber = request.AadharNumber?.Trim();
        student.MedicalConditions = request.MedicalConditions?.Trim();
        student.PersonalEmail = request.PersonalEmail?.Trim();
        student.PersonalMobile = request.PersonalMobile?.Trim();
        student.AlternateMobile = request.AlternateMobile?.Trim();
        student.PresentAddress = request.PresentAddress?.Trim();
        student.IsPermanentSame = request.IsPermanentSame;
        student.PermanentAddress = request.IsPermanentSame ? request.PresentAddress?.Trim() : request.PermanentAddress?.Trim();
        student.PreviousSchool = request.PreviousSchool?.Trim();
        student.PreviousBoard = request.PreviousBoard?.Trim();
        student.PreviousPercentage = request.PreviousPercentage;
        student.PreviousYearPassing = request.PreviousYearPassing;
        student.TransferCertificateUrl = request.TransferCertificateUrl?.Trim();
        student.AdmissionDate = request.AdmissionDate;
        student.RollNumber = request.RollNumber?.Trim();
        student.Status = request.Status;
        student.PhotoUrl = request.PhotoUrl?.Trim();
        student.CustomFields = request.CustomFields;
        student.UpdatedAt = DateTime.UtcNow;

        return Result.Success(student.Adapt<StudentResponse>());
    }
}
