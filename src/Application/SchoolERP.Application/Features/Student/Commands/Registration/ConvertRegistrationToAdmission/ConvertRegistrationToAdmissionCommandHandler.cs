using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using AcademicYearEntity = SchoolERP.Domain.Academic.Entities.AcademicYear;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;
using BranchEntity = SchoolERP.Domain.Tenants.Entities.Branch;
using ClassEntity = SchoolERP.Domain.Academic.Entities.Class;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;
using SectionEntity = SchoolERP.Domain.Academic.Entities.Section;

namespace SchoolERP.Application.Features.Student.Commands.Registration.ConvertRegistrationToAdmission;

public class ConvertRegistrationToAdmissionCommandHandler
    : IRequestHandler<ConvertRegistrationToAdmissionCommand, Result<AdmissionResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;
    private readonly ICurrentUserService _currentUserService;

    public ConvertRegistrationToAdmissionCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<AdmissionResponse>> Handle(
        ConvertRegistrationToAdmissionCommand command,
        CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var reg = await _dbContext.Set<RegistrationEntity>()
            .Include(r => r.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(r => r.Id == req.Id && r.BranchId == branchId.Value && !r.IsDeleted, ct);

        if (reg is null)
            return Error.NotFound("Registration", req.Id.ToString());

        if (reg.Status == "converted")
            return Error.Conflict("This registration has already been converted to admission.");

        if (reg.Status != "approved")
            return Error.Conflict($"Cannot convert registration in '{reg.Status}' status. Must be approved first.");

        var dupErr = await _dbContext.EnsureUniqueAsync<AdmissionEntity>(
            a => a.RegistrationId == reg.Id && !a.IsDeleted,
            "An admission already exists for this registration.", ct);
        if (dupErr != null) return dupErr;

        var ayErr = await _dbContext.EnsureEntityExistsAsync<AcademicYearEntity>(req.AcademicYearId, ct);
        if (ayErr != null) return ayErr;

        var classErr = await _dbContext.EnsureEntityExistsAsync<ClassEntity>(req.ClassId, ct);
        if (classErr != null) return classErr;

        var secErr = await _dbContext.EnsureEntityExistsAsync<SectionEntity>(req.SectionId, ct);
        if (secErr != null) return secErr;

        var now = DateTime.UtcNow;
        var admission = new AdmissionEntity
        {
            TenantId = tenantId,
            BranchId = branchId.Value,
            AcademicYearId = req.AcademicYearId,
            RegistrationId = reg.Id,
            EnquiryId = reg.EnquiryId,
            StudentId = reg.StudentId,
            Student = reg.Student,
            ClassId = req.ClassId,
            SectionId = req.SectionId,
            AdmissionDate = DateOnly.FromDateTime(now),
            AdmissionNumber = await GenerateAdmissionNumberAsync(branchId.Value, ct),
            CreatedBy = _currentUserService.GetUserId(),
            Status = "in_progress",
            CreatedAt = now,
            UpdatedAt = now
        };

        reg.Status = "converted";
        reg.UpdatedAt = now;

        _dbContext.Set<AdmissionEntity>().Add(admission);
        await _dbContext.SaveChangesAsync(ct);

        return Result.Success(await AdmissionResponseBuilder.BuildAsync(_dbContext, admission, reg.Student, ct));
    }

    private async Task<string> GenerateAdmissionNumberAsync(Guid branchId, CancellationToken ct)
    {
        var branchCode = await _dbContext.Set<BranchEntity>()
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(b => b.Id == branchId)
            .Select(b => b.Code)
            .FirstOrDefaultAsync(ct) ?? "BR";

        var year = DateTime.UtcNow.Year;
        var count = await _dbContext.Set<AdmissionEntity>()
            .IgnoreQueryFilters()
            .Where(a => a.BranchId == branchId && a.CreatedAt.Year == year)
            .CountAsync(ct);

        return $"{branchCode}-ADM-{year}-{(count + 1):D4}";
    }
}