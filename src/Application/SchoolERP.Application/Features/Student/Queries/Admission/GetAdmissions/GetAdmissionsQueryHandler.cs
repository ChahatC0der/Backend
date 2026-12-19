using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Queries.Admission.GetAdmissions;

public class GetAdmissionsQueryHandler : IRequestHandler<GetAdmissionsQuery, Result<PagedResponse<AdmissionResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetAdmissionsQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<PagedResponse<AdmissionResponse>>> Handle(GetAdmissionsQuery query, CancellationToken ct)
    {
        var req = query.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var q = _dbContext.Set<AdmissionEntity>()
            .AsNoTracking()
            .Include(a => a.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .Where(a => a.BranchId == branchId.Value && !a.IsDeleted);

        if (!string.IsNullOrWhiteSpace(req.Status))
            q = q.Where(a => a.Status == req.Status.Trim());

        if (req.ClassId.HasValue) q = q.Where(a => a.ClassId == req.ClassId.Value);
        if (req.SectionId.HasValue) q = q.Where(a => a.SectionId == req.SectionId.Value);
        if (req.AcademicYearId.HasValue) q = q.Where(a => a.AcademicYearId == req.AcademicYearId.Value);
        if (req.FromDate.HasValue) q = q.Where(a => a.AdmissionDate >= req.FromDate.Value);
        if (req.ToDate.HasValue) q = q.Where(a => a.AdmissionDate <= req.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(req.SearchTerm))
        {
            var term = req.SearchTerm.Trim();
            q = q.Where(a =>
                (a.AdmissionNumber != null && a.AdmissionNumber.Contains(term)) ||
                a.Student.FirstName.Contains(term) ||
                (a.Student.LastName != null && a.Student.LastName.Contains(term)) ||
                (a.Student.Family != null && a.Student.Family.Parents.Any(p =>
                    (p.Mobile != null && p.Mobile.Contains(term)) ||
                    p.FirstName.Contains(term))));
        }

        var totalCount = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((req.Page - 1) * req.Size)
            .Take(req.Size)
            .ToListAsync(ct);

        var responses = new List<AdmissionResponse>(items.Count);
        foreach (var adm in items)
        {
            responses.Add(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, adm.Student, ct));
        }

        return Result.Success(new PagedResponse<AdmissionResponse>
        {
            Data = responses,
            Page = req.Page,
            Size = req.Size,
            TotalCount = totalCount
        });
    }
}