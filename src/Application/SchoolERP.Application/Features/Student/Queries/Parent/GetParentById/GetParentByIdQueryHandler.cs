using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Queries.Parent.GetParentById;

public class GetParentByIdQueryHandler : IRequestHandler<GetParentByIdQuery, Result<ParentResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetParentByIdQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<ParentResponse>> Handle(GetParentByIdQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var parent = await _dbContext.Set<ParentEntity>()
            .AsNoTracking()
            .Include(p => p.Staff)
            .FirstOrDefaultAsync(p => p.Id == query.Id && p.BranchId == branchId.Value && !p.IsDeleted, ct);

        if (parent is null) return Error.NotFound("Parent", query.Id.ToString());

        return Result.Success(parent.Adapt<ParentResponse>());
    }
}