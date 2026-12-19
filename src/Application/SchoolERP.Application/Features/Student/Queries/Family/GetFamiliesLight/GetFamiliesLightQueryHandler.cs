// GetFamiliesLightQueryHandler.cs
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Queries.Family.GetFamiliesLight;

public class GetFamiliesLightQueryHandler : IRequestHandler<GetFamiliesLightQuery, Result<List<FamilyLightResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetFamiliesLightQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<List<FamilyLightResponse>>> Handle(GetFamiliesLightQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var list = await _dbContext.Set<FamilyEntity>()
            .AsNoTracking()
            .Include(f => f.Parents)
            .Include(f => f.Students)
            .Where(f => f.BranchId == branchId.Value && !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);

        return Result.Success(list.Adapt<List<FamilyLightResponse>>());
    }
}