using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AcademicYearEntity = SchoolERP.Domain.Academic.Entities.AcademicYear;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;

namespace SchoolERP.Application.Features.Student.Commands.Admission.UpdateAdmission;

public class UpdateAdmissionCommandHandler : IRequestHandler<UpdateAdmissionCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public UpdateAdmissionCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<AdmissionResponse>> Handle(UpdateAdmissionCommand command, CancellationToken ct)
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

        var ayErr = await _dbContext.EnsureEntityExistsAsync<AcademicYearEntity>(req.AcademicYearId, ct);
        if (ayErr != null) return ayErr;

        var classErr = await _dbContext.EnsureEntityExistsAsync<ClassEntity>(req.ClassId, ct);
        if (classErr != null) return classErr;

        var secErr = await _dbContext.EnsureEntityExistsAsync<SectionEntity>(req.SectionId, ct);
        if (secErr != null) return secErr;

        adm.AcademicYearId = req.AcademicYearId;
        adm.ClassId = req.ClassId;
        adm.SectionId = req.SectionId;
        adm.AdmissionDate = req.AdmissionDate;
        adm.RollNumber = req.RollNumber?.Trim();
        adm.JoiningDate = req.JoiningDate;
        adm.TransportRouteId = req.TransportRouteId;
        adm.UpdatedAt = DateTime.UtcNow;

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, adm, adm.Student, ct));
    }
}