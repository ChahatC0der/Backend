using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;

namespace SchoolERP.Application.Features.Student.Commands.Student.BulkPatchStudent;

public class BulkPatchStudentCommandHandler : IRequestHandler<BulkPatchStudentCommand, Result<int>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public BulkPatchStudentCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<int>> Handle(BulkPatchStudentCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        if (req.Ids is null || req.Ids.Count == 0)
            return Error.Validation("At least one student ID is required.");

        if (req.FamilyId.HasValue)
        {
            var famErr = await _dbContext.EnsureEntityExistsAsync<FamilyEntity>(req.FamilyId.Value, ct);
            if (famErr != null) return famErr;
        }

        var students = await _dbContext.Set<StudentEntity>()
            .Where(s => req.Ids.Contains(s.Id) && s.BranchId == branchId.Value && !s.IsDeleted)
            .ToListAsync(ct);

        if (students.Count == 0)
            return Error.NotFound("Student", string.Join(",", req.Ids));

        var now = DateTime.UtcNow;
        foreach (var student in students)
        {
            req.Status.PatchIfProvided(v => student.Status = v);
            if (req.FamilyId.HasValue) student.FamilyId = req.FamilyId.Value;
            if (req.BloodGroupId.HasValue) student.BloodGroupId = req.BloodGroupId.Value;
            if (req.NationalityId.HasValue) student.NationalityId = req.NationalityId.Value;
            student.UpdatedAt = now;
        }

        await _dbContext.SaveChangesAsync(ct);
        return Result.Success(students.Count);
    }
}