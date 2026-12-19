using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Queries.Parent.GetParents;

public class GetParentsQueryHandler : IRequestHandler<GetParentsQuery, Result<PagedResponse<ParentResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetParentsQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<PagedResponse<ParentResponse>>> Handle(GetParentsQuery query, CancellationToken ct)
    {
        var req = query.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var q = _dbContext.Set<ParentEntity>()
            .AsNoTracking()
            .Include(p => p.Staff)
            .Where(p => p.BranchId == branchId.Value && !p.IsDeleted);

        var totalCount = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(p => p.IsPrimary)
            .ThenByDescending(p => p.CreatedAt)
            .Skip((req.Page - 1) * req.Size)
            .Take(req.Size)
            .ToListAsync(ct);

        return Result.Success(new PagedResponse<ParentResponse>
        {
            Data = items.Adapt<List<ParentResponse>>(),
            Page = req.Page,
            Size = req.Size,
            TotalCount = totalCount
        });
    }
}