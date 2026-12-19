using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Commands.Admission.RestoreAdmission;

public class RestoreAdmissionCommandHandler : IRequestHandler<RestoreAdmissionCommand, Result>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public RestoreAdmissionCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result> Handle(RestoreAdmissionCommand command, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Result.Failure(Error.Validation("Please select a branch to continue."));

        var adm = await _dbContext.Set<AdmissionEntity>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.Id == command.Id && a.BranchId == branchId.Value && a.IsDeleted, ct);

        if (adm is null) return Result.Failure(Error.NotFound("Admission", command.Id.ToString()));

        adm.IsDeleted = false;
        adm.DeletedAt = null;
        adm.UpdatedAt = DateTime.UtcNow;

        return Result.Success();
    }
}