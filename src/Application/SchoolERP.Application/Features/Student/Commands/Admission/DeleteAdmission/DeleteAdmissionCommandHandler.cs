using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Commands.Admission.DeleteAdmission;

public class DeleteAdmissionCommandHandler : IRequestHandler<DeleteAdmissionCommand, Result>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public DeleteAdmissionCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result> Handle(DeleteAdmissionCommand command, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Result.Failure(Error.Validation("Please select a branch to continue."));

        var adm = await _dbContext.Set<AdmissionEntity>()
            .FirstOrDefaultAsync(a => a.Id == command.Id && a.BranchId == branchId.Value && !a.IsDeleted, ct);

        if (adm is null) return Result.Failure(Error.NotFound("Admission", command.Id.ToString()));
        if (adm.Status == "enrolled")
            return Result.Failure(Error.Conflict("Cannot delete an admission that is already enrolled."));

        var now = DateTime.UtcNow;
        adm.IsDeleted = true;
        adm.DeletedAt = now;
        adm.UpdatedAt = now;

        return Result.Success();
    }
}