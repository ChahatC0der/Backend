using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Queries.Registration.GetRegistrations;

public class GetRegistrationsQueryHandler : IRequestHandler<GetRegistrationsQuery, Result<PagedResponse<RegistrationResponse>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetRegistrationsQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<PagedResponse<RegistrationResponse>>> Handle(GetRegistrationsQuery query, CancellationToken ct)
    {
        var request = query.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var q = _dbContext.Set<RegistrationEntity>()
            .AsNoTracking()
            .Include(r => r.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .Where(r => r.BranchId == branchId.Value && !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(request.Status))
            q = q.Where(r => r.Status == request.Status.Trim());

        if (request.ClassId.HasValue)
            q = q.Where(r => r.ClassId == request.ClassId.Value);

        if (request.AcademicYearId.HasValue)
            q = q.Where(r => r.AcademicYearId == request.AcademicYearId.Value);

        if (request.FromDate.HasValue)
            q = q.Where(r => r.CreatedAt >= request.FromDate.Value);

        if (request.ToDate.HasValue)
            q = q.Where(r => r.CreatedAt <= request.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            q = q.Where(r =>
                r.RegistrationNumber.Contains(term) ||
                r.Student.FirstName.Contains(term) ||
                (r.Student.LastName != null && r.Student.LastName.Contains(term)) ||
                (r.Student.Family != null && r.Student.Family.Parents.Any(p =>
                    (p.Mobile != null && p.Mobile.Contains(term)) ||
                    p.FirstName.Contains(term))));
        }

        var totalCount = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.Page - 1) * request.Size)
            .Take(request.Size)
            .ToListAsync(ct);

        var responses = new List<RegistrationResponse>(items.Count);
        foreach (var reg in items)
        {
            responses.Add(await ApplicantProfileBuilder.BuildRegistrationResponseAsync(_dbContext, reg, reg.Student, ct));
        }

        return Result.Success(new PagedResponse<RegistrationResponse>
        {
            Data = responses,
            Page = request.Page,
            Size = request.Size,
            TotalCount = totalCount
        });
    }
}