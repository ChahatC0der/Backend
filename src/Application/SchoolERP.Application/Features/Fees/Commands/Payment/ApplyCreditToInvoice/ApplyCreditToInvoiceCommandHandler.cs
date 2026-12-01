using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Abstractions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Fees.DTOs.Invoice;
using SchoolERP.Domain.Fees.Enums;
using SchoolERP.Domain.Fees.ValueObjects;
using SchoolERP.Domain.Shared.Results;
using InvoiceEntity = SchoolERP.Domain.Fees.Entities.Invoice;

namespace SchoolERP.Application.Features.Fees.Commands.Payment.ApplyCreditToInvoice;

public sealed class ApplyCreditToInvoiceCommandHandler : IRequestHandler<ApplyCreditToInvoiceCommand, Result<InvoiceResponse>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentTenantService _tenant;
    private readonly ICurrentBranchService _branch;
    private readonly IWalletLedgerWriter _wallet;

    public ApplyCreditToInvoiceCommandHandler(
        IApplicationDbContext db, ICurrentTenantService tenant, ICurrentBranchService branch,
        IWalletLedgerWriter wallet)
    { _db = db; _tenant = tenant; _branch = branch; _wallet = wallet; }

    public async Task<Result<InvoiceResponse>> Handle(ApplyCreditToInvoiceCommand request, CancellationToken ct)
    {
        var tenantId = _tenant.GetTenantId();
        if (tenantId == Guid.Empty)
            return Error.Validation("Tenant context is missing.");

        var branchIdNullable = _branch.GetBranchId();
        if (!branchIdNullable.HasValue || branchIdNullable.Value == Guid.Empty)
            return Error.Validation("Branch context is required.");

        var branchId = branchIdNullable.Value;

        if (request.Request.AmountToApply <= 0)
            return Error.Validation("Amount to apply must be greater than zero.");

        var amountToApply = Money.Round(request.Request.AmountToApply);

        await _db.BeginTransactionAsync(ct);
        try
        {
            var invoice = await _db.Set<InvoiceEntity>().Include(i => i.Lines).FirstOrDefaultAsync(i =>
                i.Id == request.Request.InvoiceId && i.TenantId == tenantId
                && i.BranchId == branchId && i.DeletedAt == null, ct);
            if (invoice is null)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.NotFound("Invoice", request.Request.InvoiceId.ToString());
            }

            if (invoice.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Conflict($"Cannot apply credit to a {invoice.Status} invoice.");
            }

            var outstanding = Money.Round(invoice.NetPayable - (invoice.PaidAmount + invoice.CreditAppliedAmount));
            if (outstanding <= 0)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Conflict("Invoice has no outstanding balance.");
            }

            if (amountToApply > outstanding)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return Error.Validation($"Amount exceeds outstanding of {outstanding}.");
            }

            var walletResult = await _wallet.ApplyAsync(new WalletOperation(
                StudentId: invoice.StudentId,
                TenantId: tenantId,
                AcademicYearId: invoice.AcademicYearId,
                Delta: -amountToApply,
                Type: CreditTransactionType.ManualAdjustment,
                ReferenceInvoiceId: invoice.Id,
                Reason: $"Applied to invoice {invoice.InvoiceNumber}"), ct);
            if (walletResult.IsFailure)
            {
                await _db.RollbackTransactionAsync(CancellationToken.None);
                return walletResult.Error!;
            }

            invoice.CreditAppliedAmount = Money.Round(invoice.CreditAppliedAmount + amountToApply);
            invoice.Status = invoice.PaidAmount + invoice.CreditAppliedAmount >= invoice.NetPayable
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;
            invoice.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(ct);
            await _db.CommitTransactionAsync(ct);

            // TODO (audit): await _auditWriter.LogAsync("Invoices", invoice.Id, FinancialAuditAction.Adjust, null, new { CreditApplied = amountToApply }, ct);

            return Result.Success(InvoiceResponseFactory.ToResponse(invoice));
        }
        catch
        {
            await _db.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }
    }
}