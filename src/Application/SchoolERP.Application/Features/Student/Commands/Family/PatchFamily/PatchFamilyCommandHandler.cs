using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Commands.Family.PatchFamily;

public class PatchFamilyCommandHandler : IRequestHandler<PatchFamilyCommand, Result<FamilyResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public PatchFamilyCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<FamilyResponse>> Handle(PatchFamilyCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var family = await _dbContext.Set<FamilyEntity>()
            .Include(f => f.Parents)
            .Include(f => f.Students)
            .FirstOrDefaultAsync(f => f.Id == req.Id && f.BranchId == branchId.Value && !f.IsDeleted, ct);

        if (family is null) return Error.NotFound("Family", req.Id.ToString());

        if (req.FamilyUserId.HasValue)
        {
            var dupErr = await _dbContext.EnsureUniqueAsync<FamilyEntity>(
                f => f.Id != family.Id && f.FamilyUserId == req.FamilyUserId.Value && !f.IsDeleted,
                "This user account is already linked to another family.", ct);
            if (dupErr != null) return dupErr;

            family.FamilyUserId = req.FamilyUserId.Value;
        }

        family.UpdatedAt = DateTime.UtcNow;
        return Result.Success(family.Adapt<FamilyResponse>());
    }
}