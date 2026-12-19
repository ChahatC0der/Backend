// GetFamiliesQueryHandler.cs
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Queries.Family.GetFamilies;

public class GetFamiliesQueryHandler : IRequestHandler<GetFamiliesQuery, Result<PagedResponse<FamilyResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetFamiliesQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<PagedResponse<FamilyResponse>>> Handle(GetFamiliesQuery query, CancellationToken ct)
    {
        var req = query.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var q = _dbContext.Set<FamilyEntity>()
            .AsNoTracking()
            .Include(f => f.Parents)
            .Include(f => f.Students)
            .Where(f => f.BranchId == branchId.Value && !f.IsDeleted);

        if (req.HasPortalAccount.HasValue)
            q = req.HasPortalAccount.Value
                ? q.Where(f => f.FamilyUserId != null)
                : q.Where(f => f.FamilyUserId == null);

        var totalCount = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(f => f.CreatedAt)
            .Skip((req.Page - 1) * req.Size)
            .Take(req.Size)
            .ToListAsync(ct);

        return Result.Success(new PagedResponse<FamilyResponse>
        {
            Data = items.Adapt<List<FamilyResponse>>(),
            Page = req.Page,
            Size = req.Size,
            TotalCount = totalCount
        });
    }
}