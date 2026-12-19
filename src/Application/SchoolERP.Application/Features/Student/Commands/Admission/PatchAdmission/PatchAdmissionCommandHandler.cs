using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Commands.Admission.PatchAdmission;

public class PatchAdmissionCommandHandler : IRequestHandler<PatchAdmissionCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public PatchAdmissionCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<AdmissionResponse>> Handle(PatchAdmissionCommand command, CancellationToken ct)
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
        if (adm.Status is "enrolled" or "cancelled")
            return Error.Conflict($"Cannot edit admission in '{adm.Status}' status.");

        if (req.AcademicYearId.HasValue) adm.AcademicYearId = req.AcademicYearId.Value;
        if (req.ClassId.HasValue) adm.ClassId = req.ClassId.Value;
        if (req.SectionId.HasValue) adm.SectionId = req.SectionId.Value;
        if (req.AdmissionDate.HasValue) adm.AdmissionDate = req.AdmissionDate.Value;
        req.RollNumber.PatchIfProvided(v => adm.RollNumber = v);
        if (req.JoiningDate.HasValue) adm.JoiningDate = req.JoiningDate.Value;
        if (req.TransportRouteId.HasValue) adm.TransportRouteId = req.TransportRouteId.Value;
        adm.UpdatedAt = DateTime.UtcNow;

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, adm.Student, ct));
    }
}