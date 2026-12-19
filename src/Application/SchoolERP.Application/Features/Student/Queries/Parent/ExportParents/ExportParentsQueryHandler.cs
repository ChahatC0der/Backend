using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Queries.Parent.ExportParents;

public class ExportParentsQueryHandler : IRequestHandler<ExportParentsQuery, Result<byte[]>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly IExcelExportService _excelExportService;

    public ExportParentsQueryHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        IExcelExportService excelExportService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _excelExportService = excelExportService;
    }

    public async Task<Result<byte[]>> Handle(ExportParentsQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Conflict("Please Choose a Branch");

        var items = await _dbContext.Set<ParentEntity>()
            .AsNoTracking()
            .Where(p => p.BranchId == branchId.Value && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ParentLightResponse(
                p.Id,
                p.FamilyId,
                p.ParentType,
                (p.FirstName + " " + (p.LastName ?? "")).Trim(),
                p.Mobile,
                p.IsPrimary
            ))
            .ToListAsync(ct);

        return Result.Success(_excelExportService.Export(items, "Parents"));
    }
}