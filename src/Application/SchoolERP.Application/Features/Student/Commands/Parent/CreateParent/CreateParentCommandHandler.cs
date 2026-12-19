using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Commands.Parent.CreateParent;

public class CreateParentCommandHandler : IRequestHandler<CreateParentCommand, Result<ParentResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;

    public CreateParentCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
    }

    public async Task<Result<ParentResponse>> Handle(CreateParentCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var familyErr = await _dbContext.EnsureEntityExistsAsync<FamilyEntity>(req.FamilyId, ct);
        if (familyErr != null) return familyErr;

        var parentType = req.ParentType.Trim().ToLowerInvariant();
        var mobile = string.IsNullOrWhiteSpace(req.Mobile) ? null : req.Mobile.Trim();

        // 1. Hard unique mobile per branch
        if (mobile is not null)
        {
            var conflict = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.BranchId == branchId.Value && !p.IsDeleted && p.Mobile == mobile, ct);

            if (conflict is not null)
                return Error.Conflict($"Mobile '{mobile}' is already registered with '{$"{conflict.FirstName} {conflict.LastName}".Trim()}' (FamilyId: {conflict.FamilyId}).");
        }

        // 2. ParentType cardinality (father <= 1, mother <= 1, guardian <= 2, other unlimited)
        if (parentType is "father" or "mother")
        {
            var exists = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .AnyAsync(p => p.FamilyId == req.FamilyId && !p.IsDeleted && p.ParentType == parentType, ct);

            if (exists)
                return Error.Conflict($"This family already has a {parentType}. Only one {parentType} is allowed per family.");
        }
        else if (parentType == "guardian")
        {
            var count = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .CountAsync(p => p.FamilyId == req.FamilyId && !p.IsDeleted && p.ParentType == "guardian", ct);

            if (count >= 2)
                return Error.Conflict("A family can have at most 2 guardians. Use 'other' for additional contacts.");
        }

        // 3. Enforce UQ_Parents_FamilyId_Primary
        if (req.IsPrimary)
        {
            var existingPrimaries = await _dbContext.Set<ParentEntity>()
                .Where(p => p.FamilyId == req.FamilyId && !p.IsDeleted && p.IsPrimary)
                .ToListAsync(ct);

            foreach (var p in existingPrimaries)
                p.IsPrimary = false;
        }

        var now = DateTime.UtcNow;
        var parent = req.Adapt<ParentEntity>();
        parent.TenantId = tenantId;
        parent.BranchId = branchId.Value;
        parent.ParentType = parentType;
        parent.FirstName = req.FirstName.Trim();
        parent.LastName = string.IsNullOrWhiteSpace(req.LastName) ? null : req.LastName.Trim();
        parent.Mobile = mobile;
        parent.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        parent.Occupation = string.IsNullOrWhiteSpace(req.Occupation) ? null : req.Occupation.Trim();
        parent.CreatedAt = now;
        parent.UpdatedAt = now;

        _dbContext.Set<ParentEntity>().Add(parent);
        await _dbContext.SaveChangesAsync(ct);

        return Result.Success(parent.Adapt<ParentResponse>());
    }
}