using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;

namespace SchoolERP.Application.Features.Fees.Builders;

/// <summary>
/// Verifies the logged-in user is the parent/guardian portal account for the requested student's family.
/// Family-centric mapping: Student.FamilyId -> Family.FamilyUserId (one login covers all siblings).
/// </summary>
public static class ParentChildResolver
{
    /// <summary>Returns success if currentUserId matches the student's family portal login; otherwise a Result error.</summary>
    public static async Task<Result> EnsureParentAsync(
        IApplicationDbContext db,
        long currentUserId,
        long studentId,
        CancellationToken ct = default)
    {
        if (currentUserId <= 0)
            return Result.Failure(Error.Unauthorized("Current user is not resolved."));

        var isParent = await db.Set<StudentEntity>().AsNoTracking()
            .AnyAsync(s => s.Id == studentId
                        && !s.IsDeleted
                        && s.Family != null
                        && !s.Family.IsDeleted
                        && s.Family.FamilyUserId == currentUserId, ct);

        if (!isParent)
            return Result.Failure(Error.Unauthorized("You do not have access to this student."));

        return Result.Success(true);
    }
}