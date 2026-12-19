using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Queries.Admission.GetAdmissionById;

public class GetAdmissionByIdQueryHandler : IRequestHandler<GetAdmissionByIdQuery, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetAdmissionByIdQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<AdmissionResponse>> Handle(GetAdmissionByIdQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var adm = await _dbContext.Set<AdmissionEntity>()
            .AsNoTracking()
            .Include(a => a.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(a => a.Id == query.Id && a.BranchId == branchId.Value && !a.IsDeleted, ct);

        if (adm is null) return Error.NotFound("Admission", query.Id.ToString());

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, adm.Student, ct));
    }
}