using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Queries.Parent.GetParentsLight;

public class GetParentsLightQueryHandler : IRequestHandler<GetParentsLightQuery, Result<List<ParentLightResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetParentsLightQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<List<ParentLightResponse>>> Handle(GetParentsLightQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var q = _dbContext.Set<ParentEntity>()
            .AsNoTracking()
            .Where(p => p.BranchId == branchId.Value && !p.IsDeleted);

        var list = await q
            .OrderByDescending(p => p.IsPrimary)
            .ThenBy(p => p.FirstName)
            .ToListAsync(ct);

        return Result.Success(list.Adapt<List<ParentLightResponse>>());
    }
}