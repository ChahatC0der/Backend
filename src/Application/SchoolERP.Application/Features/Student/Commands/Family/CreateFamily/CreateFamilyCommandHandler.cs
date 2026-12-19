using Mapster;
using MediatR;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Commands.Family.CreateFamily;

public class CreateFamilyCommandHandler : IRequestHandler<CreateFamilyCommand, Result<FamilyResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;

    public CreateFamilyCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
    }

    public async Task<Result<FamilyResponse>> Handle(CreateFamilyCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        if (req.FamilyUserId.HasValue)
        {
            var dupErr = await _dbContext.EnsureUniqueAsync<FamilyEntity>(
                f => f.FamilyUserId == req.FamilyUserId.Value && !f.IsDeleted,
                "This user account is already linked to another family.", ct);
            if (dupErr != null) return dupErr;
        }

        var now = DateTime.UtcNow;
        var family = new FamilyEntity
        {
            TenantId = tenantId,
            BranchId = branchId.Value,
            FamilyUserId = req.FamilyUserId,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Set<FamilyEntity>().Add(family);
        await _dbContext.SaveChangesAsync(ct);

        return Result.Success(family.Adapt<FamilyResponse>());
    }
}