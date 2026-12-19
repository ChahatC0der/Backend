using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Queries.Family.GetFamilyDetailed;

public class GetFamilyDetailedQueryHandler : IRequestHandler<GetFamilyDetailedQuery, Result<FamilyDetailedResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetFamilyDetailedQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<FamilyDetailedResponse>> Handle(GetFamilyDetailedQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var family = await _dbContext.Set<FamilyEntity>()
            .AsNoTracking()
            .Include(f => f.Parents)
                .ThenInclude(p => p.Staff)
            .Include(f => f.Students.Where(s => !s.IsDeleted))
            .FirstOrDefaultAsync(f => f.Id == query.Id && f.BranchId == branchId.Value && !f.IsDeleted, ct);

        if (family is null)
            return Error.NotFound("Family", query.Id.ToString());

        var primary = family.Parents.FirstOrDefault(p => p.IsPrimary);
        var primaryName = primary is not null
            ? $"{primary.FirstName} {primary.LastName}".Trim()
            : null;

        var parents = family.Parents
            .OrderByDescending(p => p.IsPrimary)
            .ToList()
            .Adapt<List<ParentResponse>>();

        var students = family.Students
            .OrderBy(s => s.DateOfBirth)
            .ToList()
            .Adapt<List<StudentLightResponse>>();

        return Result.Success(new FamilyDetailedResponse(
            Id: family.Id,
            TenantId: family.TenantId,
            BranchId: family.BranchId,
            FamilyUserId: family.FamilyUserId,
            PrimaryParentName: primaryName,
            PrimaryParentMobile: primary?.Mobile,
            Parents: parents,
            Students: students,
            CreatedAt: family.CreatedAt,
            UpdatedAt: family.UpdatedAt
        ));
    }
}