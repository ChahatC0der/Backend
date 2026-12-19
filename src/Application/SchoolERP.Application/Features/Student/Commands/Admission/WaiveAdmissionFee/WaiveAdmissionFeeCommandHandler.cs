using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Commands.Admission.WaiveAdmissionFee;

public class WaiveAdmissionFeeCommandHandler : IRequestHandler<WaiveAdmissionFeeCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public WaiveAdmissionFeeCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<AdmissionResponse>> Handle(WaiveAdmissionFeeCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var adm = await _dbContext.Set<AdmissionEntity>()
            .Include(a => a.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(a => a.Id == req.Id && a.BranchId == branchId.Value && !a.IsDeleted, ct);

        if (adm is null) return Error.NotFound("Admission", req.Id.ToString());
        if (adm.Status == "cancelled") return Error.Conflict("Cannot waive fee for a cancelled admission.");
        if (adm.FirstFeePaid) return Error.Conflict("First admission fee is already paid or waived.");

        adm.FirstFeePaid = true;
        adm.FirstFeeAmount = 0;
        adm.FirstFeePaymentMode = "waived";
        adm.FirstFeePaymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        adm.UpdatedAt = DateTime.UtcNow;

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, adm.Student, ct));
    }
}