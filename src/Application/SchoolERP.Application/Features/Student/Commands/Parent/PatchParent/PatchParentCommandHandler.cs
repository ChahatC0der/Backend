using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Extensions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Commands.Parent.PatchParent;

public class PatchParentCommandHandler : IRequestHandler<PatchParentCommand, Result<ParentResponse>>
{
    private static readonly HashSet<string> AllowedParentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "father", "mother", "guardian", "other" };

    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public PatchParentCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<ParentResponse>> Handle(PatchParentCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var parent = await _dbContext.Set<ParentEntity>()
            .Include(p => p.Staff)
            .FirstOrDefaultAsync(p => p.Id == req.Id && p.BranchId == branchId.Value && !p.IsDeleted, ct);

        if (parent is null) return Error.NotFound("Parent", req.Id.ToString());

        var willBePrimary = req.IsPrimary ?? parent.IsPrimary;

        // 1. ParentType validation & cardinality (father <= 1, mother <= 1, guardian <= 2, other unlimited)
        string? nextType = null;
        if (!string.IsNullOrWhiteSpace(req.ParentType))
        {
            nextType = req.ParentType.Trim().ToLowerInvariant();
            if (!AllowedParentTypes.Contains(nextType))
                return Error.Validation("ParentType must be father, mother, guardian, or other.");

            if (nextType != parent.ParentType)
            {
                if (nextType is "father" or "mother")
                {
                    var exists = await _dbContext.Set<ParentEntity>()
                        .AsNoTracking()
                        .AnyAsync(p => p.FamilyId == parent.FamilyId
                                    && p.Id != parent.Id
                                    && !p.IsDeleted
                                    && p.ParentType == nextType, ct);

                    if (exists)
                        return Error.Conflict($"This family already has a {nextType}. Only one {nextType} is allowed per family.");
                }
                else if (nextType == "guardian")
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
            }
        }

        // 2. Mobile validation & hard uniqueness check
        string? nextMobile = null;
        if (req.Mobile is not null)
        {
            if (string.IsNullOrWhiteSpace(req.Mobile))
            {
                if (willBePrimary)
                    return Error.Validation("Primary parent mobile number is required.");
            }
            else
            {
                nextMobile = req.Mobile.Trim();
                if (!string.Equals(nextMobile, parent.Mobile, StringComparison.OrdinalIgnoreCase))
                {
                    var conflict = await _dbContext.Set<ParentEntity>()
                        .AsNoTracking()
                        .Where(p => p.TenantId == parent.TenantId
                                 && p.BranchId == branchId.Value
                                 && p.Id != parent.Id
                                 && !p.IsDeleted
                                 && p.Mobile == nextMobile)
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
                            ? Error.Conflict($"Mobile '{nextMobile}' already exists on active parent '{fullName}' in a deleted family (FamilyId: {conflict.FamilyId}).")
                            : Error.Conflict($"Mobile '{nextMobile}' is already registered with '{fullName}' (FamilyId: {conflict.FamilyId}).");
                    }
                }
            }
        }

        // 3. Enforce primary mobile & UQ_Parents_FamilyId_Primary
        var now = DateTime.UtcNow;
        if (req.IsPrimary == true && !parent.IsPrimary)
        {
            if (string.IsNullOrWhiteSpace(nextMobile ?? parent.Mobile))
                return Error.Validation("Primary parent mobile number is required.");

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

        if (nextType is not null) parent.ParentType = nextType;
        req.FirstName.PatchIfProvided(v => parent.FirstName = v);
        req.LastName.PatchIfProvided(v => parent.LastName = v);
        req.Email.PatchIfProvided(v => parent.Email = v);
        if (nextMobile is not null) parent.Mobile = nextMobile;
        req.Occupation.PatchIfProvided(v => parent.Occupation = v);
        if (req.IsPrimary.HasValue) parent.IsPrimary = req.IsPrimary.Value;
        if (req.StaffId.HasValue) parent.StaffId = req.StaffId.Value;

        parent.UpdatedAt = now;

        return Result.Success(parent.Adapt<ParentResponse>());
    }
}