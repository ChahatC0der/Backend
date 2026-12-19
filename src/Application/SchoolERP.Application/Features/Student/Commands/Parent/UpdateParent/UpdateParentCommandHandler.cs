using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Commands.Parent.UpdateParent;

public class UpdateParentCommandHandler : IRequestHandler<UpdateParentCommand, Result<ParentResponse>>
{
    private static readonly HashSet<string> AllowedParentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "father", "mother", "guardian", "other" };

    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public UpdateParentCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<ParentResponse>> Handle(UpdateParentCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var entityRes = await _dbContext.GetEntityAsync<ParentEntity>(
            p => p.Id == req.Id && p.BranchId == branchId.Value && !p.IsDeleted,
            "Parent", req.Id.ToString(), ct);
        if (entityRes.IsFailure) return entityRes.Error!;

        var parent = entityRes.Value;

        var parentType = req.ParentType.Trim().ToLowerInvariant();
        if (!AllowedParentTypes.Contains(parentType))
            return Error.Validation("ParentType must be father, mother, guardian, or other.");

        var mobile = string.IsNullOrWhiteSpace(req.Mobile) ? null : req.Mobile.Trim();
        if (req.IsPrimary && mobile is null)
            return Error.Validation("Primary parent mobile number is required.");

        // 1. Hard unique mobile check
        if (mobile is not null)
        {
            var conflict = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .Where(p => p.TenantId == parent.TenantId
                         && p.BranchId == branchId.Value
                         && p.Id != parent.Id
                         && !p.IsDeleted
                         && p.Mobile == mobile)
                .Select(p => new
                {
                    p.FamilyId,
                    p.FirstName,
                    p.LastName,
                    FamilyIsDeleted = p.Family.IsDeleted
                })
                .FirstOrDefaultAsync(ct);

            if (conflict is not null)
            {
                var fullName = $"{conflict.FirstName} {conflict.LastName}".Trim();
                return conflict.FamilyIsDeleted
                    ? Error.Conflict($"Mobile '{mobile}' already exists on active parent '{fullName}' in a deleted family (FamilyId: {conflict.FamilyId}).")
                    : Error.Conflict($"Mobile '{mobile}' is already registered with '{fullName}' (FamilyId: {conflict.FamilyId}).");
            }
        }

        // 2. Cardinality rules (father <= 1, mother <= 1, guardian <= 2, other unlimited)
        if (parentType is "father" or "mother")
        {
            var exists = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .AnyAsync(p => p.FamilyId == parent.FamilyId
                            && p.Id != parent.Id
                            && !p.IsDeleted
                            && p.ParentType == parentType, ct);

            if (exists)
                return Error.Conflict($"This family already has a {parentType}. Only one {parentType} is allowed per family.");
        }
        else if (parentType == "guardian")
        {
            var count = await _dbContext.Set<ParentEntity>()
                .AsNoTracking()
                .CountAsync(p => p.FamilyId == parent.FamilyId
                              && p.Id != parent.Id
                              && !p.IsDeleted
                              && p.ParentType == "guardian", ct);

            if (count >= 2)
                return Error.Conflict("A family can have at most 2 guardians. Use 'other' for additional contacts.");
        }

        // 3. Enforce UQ_Parents_FamilyId_Primary
        var now = DateTime.UtcNow;
        if (req.IsPrimary && !parent.IsPrimary)
        {
            var existingPrimaries = await _dbContext.Set<ParentEntity>()
                .Where(p => p.FamilyId == parent.FamilyId
                         && p.Id != parent.Id
                         && !p.IsDeleted
                         && p.IsPrimary)
                .ToListAsync(ct);

            if (existingPrimaries.Count > 0)
            {
                foreach (var p in existingPrimaries)
                {
                    p.IsPrimary = false;
                    p.UpdatedAt = now;
                }

                await _dbContext.SaveChangesAsync(ct);
            }
        }

        parent.ParentType = parentType;
        parent.FirstName = req.FirstName.Trim();
        parent.LastName = string.IsNullOrWhiteSpace(req.LastName) ? null : req.LastName.Trim();
        parent.Mobile = mobile;
        parent.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        parent.Occupation = string.IsNullOrWhiteSpace(req.Occupation) ? null : req.Occupation.Trim();
        parent.IsPrimary = req.IsPrimary;
        parent.StaffId = req.StaffId;
        parent.UpdatedAt = now;

        return Result.Success(parent.Adapt<ParentResponse>());
    }
}