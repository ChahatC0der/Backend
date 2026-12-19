// ExportFamiliesQueryHandler.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Queries.Family.ExportFamilies;

public class ExportFamiliesQueryHandler : IRequestHandler<ExportFamiliesQuery, Result<byte[]>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly IExcelExportService _excelExportService;

    public ExportFamiliesQueryHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        IExcelExportService excelExportService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _excelExportService = excelExportService;
    }

    public async Task<Result<byte[]>> Handle(ExportFamiliesQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Conflict("Please Choose a Branch");

        var items = await _dbContext.Set<FamilyEntity>()
            .AsNoTracking()
            .Where(f => f.BranchId == branchId.Value && !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new FamilyLightResponse(
                f.Id,
                f.FamilyUserId,
                f.Parents.Where(p => p.IsPrimary)
                    .Select(p => (p.FirstName + " " + (p.LastName ?? "")).Trim())
                    .FirstOrDefault(),
                f.Parents.Where(p => p.IsPrimary)
                    .Select(p => p.Mobile)
                    .FirstOrDefault(),
                f.Students.Count(s => !s.IsDeleted)
            ))
            .ToListAsync(ct);

        return Result.Success(_excelExportService.Export(items, "Families"));
    }
}