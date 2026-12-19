using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Queries.Family.LookupFamily;

public class LookupFamilyQueryHandler : IRequestHandler<LookupFamilyQuery, Result<List<FamilyLookupResponse>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentTenantService _tenantService;
    private readonly ICurrentBranchService _branchService;

    public LookupFamilyQueryHandler(
        IApplicationDbContext db,
        ICurrentTenantService tenantService,
        ICurrentBranchService branchService)
    {
        _db = db;
        _tenantService = tenantService;
        _branchService = branchService;
    }

    public async Task<Result<List<FamilyLookupResponse>>> Handle(LookupFamilyQuery request, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        if (string.IsNullOrWhiteSpace(request.Mobile) && string.IsNullOrWhiteSpace(request.Query))
            return Result.Success(new List<FamilyLookupResponse>());

        var parentsQuery = _db.Set<ParentEntity>()
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.BranchId == branchId.Value && !p.Family.IsDeleted);

        if (!string.IsNullOrWhiteSpace(request.Mobile))
        {
            var m = request.Mobile.Trim();
            parentsQuery = parentsQuery.Where(p => p.Mobile != null && p.Mobile.Contains(m));
        }

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var q = request.Query.Trim();
            parentsQuery = parentsQuery.Where(p =>
                p.FirstName.Contains(q) ||
                (p.LastName != null && p.LastName.Contains(q)) ||
                (p.Mobile != null && p.Mobile.Contains(q)));
        }

        var familyIds = await parentsQuery
            .Select(p => p.FamilyId)
            .Distinct()
            .Take(10)
            .ToListAsync(ct);

        if (familyIds.Count == 0)
            return Result.Success(new List<FamilyLookupResponse>());

        var families = await _db.Set<FamilyEntity>()
            .AsNoTracking()
            .Include(f => f.Parents)
            .Include(f => f.Students.Where(s => !s.IsDeleted))
            .Where(f => familyIds.Contains(f.Id) && !f.IsDeleted)
            .ToListAsync(ct);

        var result = families.Select(f => new FamilyLookupResponse(
            FamilyId: f.Id,
            FamilyUserId: f.FamilyUserId,
            Parents: f.Parents
                .OrderByDescending(p => p.IsPrimary)
                .Select(p => new FamilyLookupParentDto(
                    p.Id, p.ParentType, $"{p.FirstName} {p.LastName}".Trim(), p.Mobile, p.Email, p.IsPrimary
                )).ToList(),
            Students: f.Students
                .Select(s => new FamilyLookupStudentDto(
                    s.Id, $"{s.FirstName} {s.LastName}".Trim(), s.EnrollmentId, s.Status
                )).ToList()
        )).ToList();

        return Result.Success(result);
    }
}