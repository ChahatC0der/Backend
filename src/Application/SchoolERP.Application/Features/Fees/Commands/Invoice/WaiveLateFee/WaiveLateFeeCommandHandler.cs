using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Fees.DTOs.Invoice;
using SchoolERP.Domain.Fees.Enums;
using SchoolERP.Domain.Fees.ValueObjects;
using SchoolERP.Domain.Shared.Results;
using InvoiceEntity = SchoolERP.Domain.Fees.Entities.Invoice;
// using LateFeeLogEntity = SchoolERP.Domain.Fees.Entities.LateFeeLog;

namespace SchoolERP.Application.Features.Fees.Commands.Invoice.WaiveLateFee;

public sealed class WaiveLateFeeCommandHandler : IRequestHandler<WaiveLateFeeCommand, Result<InvoiceResponse>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentTenantService _tenant;
    private readonly ICurrentBranchService _branch;
    private readonly ICurrentUserService _user;

    public WaiveLateFeeCommandHandler(IApplicationDbContext db, ICurrentTenantService tenant,
                                      ICurrentBranchService branch, ICurrentUserService user)
    { _db = db; _tenant = tenant; _branch = branch; _user = user; }

    public async Task<Result<InvoiceResponse>> Handle(WaiveLateFeeCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.GetTenantId();
        if (tenantId == Guid.Empty)
            return Error.Validation("Tenant context is missing.");

        var branchIdNullable = _branch.GetBranchId();
        if (!branchIdNullable.HasValue || branchIdNullable.Value == Guid.Empty)
            return Error.Validation("Branch context is required.");

        var branchId = branchIdNullable.Value;

        if (string.IsNullOrWhiteSpace(request.Request.WaiverReason))
            return Error.Validation("Waiver reason is required.");

        if (request.Request.WaiveAmount.HasValue && request.Request.WaiveAmount.Value <= 0)
            return Error.Validation("Waive amount must be greater than zero.");

        await _db.BeginTransactionAsync(ct);
        try
        {
            var invoice = await _db.Set<InvoiceEntity>().Include(i => i.Lines).FirstOrDefaultAsync(i =>
                i.Id == request.InvoiceId && i.TenantId == tenantId && i.BranchId == branchId && i.DeletedAt == null, ct);
            if (invoice is null)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.NotFound("Invoice", request.InvoiceId.ToString());
            }

            if (invoice.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Conflict($"Cannot waive late fee on a {invoice.Status} invoice.");
            }

            if (invoice.LateFeeAmount <= 0)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Validation("Invoice has no late fee to waive.");
            }

            var waiveAmount = Money.Round(request.Request.WaiveAmount ?? invoice.LateFeeAmount);
            if (waiveAmount > invoice.LateFeeAmount)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Validation($"Waive amount exceeds current late fee of {invoice.LateFeeAmount}.");
            }

            var remaining = waiveAmount;
            foreach (var line in invoice.Lines.Where(l => l.IsLateFeeLine && l.Amount > 0).OrderBy(l => l.Id))
            {
                if (remaining <= 0) break;
                var take = Math.Min(remaining, line.Amount);
                line.Amount = Money.Round(line.Amount - take);
                line.NetAmount = line.Amount;
                remaining = Money.Round(remaining - take);
            }

            invoice.LateFeeAmount = Money.Round(invoice.Lines.Where(l => l.IsLateFeeLine).Sum(l => l.Amount));
            invoice.NetPayable = Money.Round(invoice.TotalAmount - invoice.ConcessionAmount + invoice.LateFeeAmount);
            invoice.UpdatedAt = DateTime.UtcNow;

            // var todayStart = DateTime.UtcNow.Date;
            // var tomorrowStart = todayStart.AddDays(1);
            // var log = await _db.Set<LateFeeLogEntity>().FirstOrDefaultAsync(l =>
            //     l.InvoiceId == invoice.Id &&
            //     l.CalculatedDate >= todayStart && l.CalculatedDate < tomorrowStart, ct);
            //
            // var reason = request.Request.WaiverReason.Trim();
            // var userId = _user.GetUserId();
            //
            // if (log is null)
            // {
            //     log = new LateFeeLogEntity
            //     {
            //         InvoiceId = invoice.Id,
            //         CalculatedDate = DateTime.UtcNow,
            //         LateFeeAmount = invoice.LateFeeAmount,
            //         WaivedAmount = waiveAmount,
            //         WaivedBy = userId,
            //         WaiverReason = reason,
            //         CreatedAt = DateTime.UtcNow,
            //     };
            //     _db.Set<LateFeeLogEntity>().Add(log);
            // }
            // else
            // {
            //     log.LateFeeAmount = invoice.LateFeeAmount;
            //     log.WaivedAmount = Money.Round((log.WaivedAmount ?? 0m) + waiveAmount);
            //     log.WaivedBy = userId;
            //     log.WaiverReason = reason;
            //     log.UpdatedAt = DateTime.UtcNow;
            // }

            await _db.SaveChangesAsync(ct);
            await _db.CommitTransactionAsync(ct);

            return Result.Success(InvoiceResponseFactory.ToResponse(invoice));
        }
        catch
        {
            await _db.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }
    }
}