using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;
using ParentEntity = SchoolERP.Domain.Student.Entities.Parent;

namespace SchoolERP.Application.Features.Student.Builders;

public static class FamilyResolver
{
    private static readonly HashSet<string> AllowedParentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "father", "mother", "guardian", "other" };

    /// <summary>
    /// Mode A (explicitFamilyId != null): Existing family validate & return (no duplicate parents created).
    /// Mode B (explicitFamilyId == null):
    ///   1. Validates parent types, cardinality (father &lt;= 1, mother &lt;= 1, guardian &lt;= 2, other unlimited),
    ///      primary mobile, and intra-request mobile uniqueness.
    ///   2. HARD check: ANY input parent's Mobile against active Parents (ForceCreateNewFamily CANNOT bypass).
    ///   3. SOFT check: ANY input parent's FirstName + LastName against active Parents
    ///      (bypassed only when forceCreateNewFamily == true).
    /// </summary>
    public static async Task<Result<FamilyEntity>> ResolveOrCreateAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid branchId,
        long? explicitFamilyId,
        List<RegistrationParentInput>? parentsInput,
        bool forceCreateNewFamily,
        CancellationToken ct)
    {
        // ==================== MODE A: EXISTING FAMILY (Sibling) ====================
        if (explicitFamilyId.HasValue)
        {
            var existingFamily = await db.Set<FamilyEntity>()
                .Include(f => f.Parents.Where(p => !p.IsDeleted))
                .FirstOrDefaultAsync(f => f.Id == explicitFamilyId.Value
                                       && f.TenantId == tenantId
                                       && f.BranchId == branchId
                                       && !f.IsDeleted, ct);

            if (existingFamily is null)
                return Error.NotFound("Family", explicitFamilyId.Value.ToString());

            return Result.Success(existingFamily);
        }

        // ==================== MODE B: NEW FAMILY ====================
        if (parentsInput is null || parentsInput.Count == 0)
            return Error.Validation("At least one parent/guardian is required when FamilyId is not provided.");

        foreach (var p in parentsInput)
        {
            if (string.IsNullOrWhiteSpace(p.ParentType) || !AllowedParentTypes.Contains(p.ParentType.Trim()))
                return Error.Validation("ParentType must be father, mother, guardian, or other.");

            if (string.IsNullOrWhiteSpace(p.FirstName))
                return Error.Validation("Parent FirstName is required.");
        }

        // Cardinality rules: father <= 1, mother <= 1, guardian <= 2, other unlimited
        var fatherCount = parentsInput.Count(p => p.ParentType.Trim().Equals("father", StringComparison.OrdinalIgnoreCase));
        var motherCount = parentsInput.Count(p => p.ParentType.Trim().Equals("mother", StringComparison.OrdinalIgnoreCase));
        var guardianCount = parentsInput.Count(p => p.ParentType.Trim().Equals("guardian", StringComparison.OrdinalIgnoreCase));

        if (fatherCount > 1)
            return Error.Validation("Only one father is allowed per family.");
        if (motherCount > 1)
            return Error.Validation("Only one mother is allowed per family.");
        if (guardianCount > 2)
            return Error.Validation("At most two guardians are allowed per family. Use 'other' for additional contacts.");

        var primaryParent = parentsInput.FirstOrDefault(p => p.IsPrimary) ?? parentsInput[0];
        if (string.IsNullOrWhiteSpace(primaryParent.Mobile))
            return Error.Validation("Primary parent mobile number is required.");

        // Intra-request duplicate mobile guard
        var normalizedMobiles = parentsInput
            .Where(p => !string.IsNullOrWhiteSpace(p.Mobile))
            .Select(p => p.Mobile!.Trim())
            .ToList();

        if (normalizedMobiles.Count != normalizedMobiles.Distinct(StringComparer.OrdinalIgnoreCase).Count())
            return Error.Validation("Each parent must have a unique mobile number.");

        // HARD CHECK: Mobile uniqueness (ForceCreateNewFamily CANNOT bypass this)
        var mobileConflict = await CheckMobileConflictAsync(
            db, tenantId, branchId, normalizedMobiles, ct);

        if (mobileConflict is not null)
            return mobileConflict;

        // SOFT CHECK: Parent name match (ONLY this is bypassed by ForceCreateNewFamily = true)
        if (!forceCreateNewFamily)
        {
            var nameConflict = await CheckExistingFamilyNameConflictAsync(
                db, tenantId, branchId, parentsInput, ct);

            if (nameConflict is not null)
                return nameConflict;
        }

        var now = DateTime.UtcNow;
        var newFamily = new FamilyEntity
        {
            TenantId = tenantId,
            BranchId = branchId,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var primaryAssigned = false;
        foreach (var p in parentsInput)
        {
            var isPrimary = p.IsPrimary && !primaryAssigned;
            if (isPrimary) primaryAssigned = true;

            newFamily.Parents.Add(new ParentEntity
            {
                TenantId = tenantId,
                BranchId = branchId,
                ParentType = p.ParentType.Trim().ToLowerInvariant(),
                FirstName = p.FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(p.LastName) ? null : p.LastName.Trim(),
                Mobile = string.IsNullOrWhiteSpace(p.Mobile) ? null : p.Mobile.Trim(),
                Email = string.IsNullOrWhiteSpace(p.Email) ? null : p.Email.Trim(),
                Occupation = string.IsNullOrWhiteSpace(p.Occupation) ? null : p.Occupation.Trim(),
                IsPrimary = isPrimary,
                StaffId = p.StaffId,
                CreatedAt = now,
                UpdatedAt = now,
            });
        }

        if (!primaryAssigned && newFamily.Parents.Count > 0)
            newFamily.Parents.First().IsPrimary = true;

        db.Set<FamilyEntity>().Add(newFamily);
        return Result.Success(newFamily);
    }

    private static async Task<Error?> CheckMobileConflictAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid branchId,
        List<string> allMobiles,
        CancellationToken ct)
    {
        if (allMobiles.Count == 0)
            return null;

        // Matches UX_Parents_BranchId_Mobile (IsDeleted = 0 AND Mobile IS NOT NULL)
        var mobileMatch = await db.Set<ParentEntity>()
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId
                     && p.BranchId == branchId
                     && !p.IsDeleted
                     && p.Mobile != null
                     && allMobiles.Contains(p.Mobile))
            .Select(p => new
            {
                p.FamilyId,
                p.FirstName,
                p.LastName,
                p.Mobile,
                FamilyIsDeleted = p.Family.IsDeleted
            })
            .FirstOrDefaultAsync(ct);

        if (mobileMatch is null)
            return null;

        var fullName = $"{mobileMatch.FirstName} {mobileMatch.LastName}".Trim();

        if (mobileMatch.FamilyIsDeleted)
        {
            return Error.Conflict(
                $"Mobile '{mobileMatch.Mobile}' already exists on an active parent record '{fullName}' inside a deleted family (FamilyId: {mobileMatch.FamilyId}). " +
                "Restore that family or use a different mobile number.");
        }

        return Error.Conflict(
            $"A family already exists with mobile '{mobileMatch.Mobile}' (FamilyId: {mobileMatch.FamilyId}, Parent: {fullName}). " +
            "Use existing FamilyId instead — duplicate mobile is not allowed even with ForceCreateNewFamily = true.");
    }

    private static async Task<Error?> CheckExistingFamilyNameConflictAsync(
        IApplicationDbContext db,
        Guid tenantId,
        Guid branchId,
        List<RegistrationParentInput> parentsInput,
        CancellationToken ct)
    {
        var nameCandidates = parentsInput
            .Where(p => !string.IsNullOrWhiteSpace(p.FirstName))
            .Select(p => new
            {
                First = p.FirstName.Trim().ToLower(),
                Last = string.IsNullOrWhiteSpace(p.LastName) ? null : p.LastName.Trim().ToLower()
            })
            .Distinct()
            .ToList();

        if (nameCandidates.Count == 0)
            return null;

        var firstNames = nameCandidates.Select(n => n.First).Distinct().ToList();

        var dbCandidates = await db.Set<ParentEntity>()
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId
                     && p.BranchId == branchId
                     && !p.IsDeleted
                     && !p.Family.IsDeleted
                     && firstNames.Contains(p.FirstName.ToLower()))
            .Select(p => new { p.FamilyId, p.FirstName, p.LastName, p.Mobile })
            .ToListAsync(ct);

        var nameMatch = dbCandidates.FirstOrDefault(dbP =>
        {
            var dbFirst = dbP.FirstName.Trim().ToLower();
            var dbLast = string.IsNullOrWhiteSpace(dbP.LastName) ? null : dbP.LastName.Trim().ToLower();

            return nameCandidates.Any(c => c.First == dbFirst && c.Last == dbLast);
        });

        if (nameMatch is null)
            return null;

        var fullName = $"{nameMatch.FirstName} {nameMatch.LastName}".Trim();
        return Error.Conflict(
            $"A family already exists with parent name '{fullName}' (FamilyId: {nameMatch.FamilyId}, Mobile: {nameMatch.Mobile ?? "N/A"}). " +
            "Use existing FamilyId or set ForceCreateNewFamily = true.");
    }
}