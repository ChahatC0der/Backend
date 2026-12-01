using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Abstractions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Fees.Enums;
using SchoolERP.Domain.Shared.Results;
using InvoiceEntity = SchoolERP.Domain.Fees.Entities.Invoice;

namespace SchoolERP.Application.Features.Fees.Commands.Invoice.MarkOverdueInvoices;

public sealed class MarkOverdueInvoicesCommandHandler : IRequestHandler<MarkOverdueInvoicesCommand, Result<int>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentTenantService _tenant;
    private readonly ICurrentBranchService _branch;

    public MarkOverdueInvoicesCommandHandler(
        IApplicationDbContext db, ICurrentTenantService tenant, ICurrentBranchService branch)
    { _db = db; _tenant = tenant; _branch = branch; }

    public async Task<Result<int>> Handle(MarkOverdueInvoicesCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.GetTenantId();
        if (tenantId == Guid.Empty)
            return Error.Validation("Tenant context is missing.");

        var branchIdNullable = _branch.GetBranchId();
        if (!branchIdNullable.HasValue || branchIdNullable.Value == Guid.Empty)
            return Error.Validation("Branch context is required.");

        var branchId = branchIdNullable.Value;
        var now = DateTime.UtcNow;

        var query = _db.Set<InvoiceEntity>().Where(i =>
            i.TenantId == tenantId
            && i.BranchId == branchId
            && i.DeletedAt == null
            && (i.Status == InvoiceStatus.Sent || i.Status == InvoiceStatus.PartiallyPaid)
            && i.DueDate < now
            && (i.NetPayable - i.PaidAmount - i.CreditAppliedAmount) > 0);

        if (request.AcademicYearId.HasValue)
            query = query.Where(i => i.AcademicYearId == request.AcademicYearId.Value);

        var candidates = await query.ToListAsync(ct);
        if (candidates.Count == 0)
            return Result.Success(0);

        await _db.BeginTransactionAsync(ct);
        try
        {
            foreach (var inv in candidates)
            {
                inv.Status = InvoiceStatus.Overdue;
                inv.UpdatedAt = now;
            }

            await _db.SaveChangesAsync(ct);
            await _db.CommitTransactionAsync(ct);

            return Result.Success(candidates.Count);
        }
        catch
        {
            await _db.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }
    }
}