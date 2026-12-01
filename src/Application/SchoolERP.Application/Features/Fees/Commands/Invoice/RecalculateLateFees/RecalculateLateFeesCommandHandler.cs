using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Abstractions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Fees.Builders;
using SchoolERP.Application.Features.Fees.DTOs.Invoice;
using SchoolERP.Domain.Fees.Enums;
using SchoolERP.Domain.Fees.ValueObjects;
using SchoolERP.Domain.Shared.Results;
using InvoiceEntity = SchoolERP.Domain.Fees.Entities.Invoice;
using InvoiceLineEntity = SchoolERP.Domain.Fees.Entities.InvoiceLine;
// using LateFeeLogEntity = SchoolERP.Domain.Fees.Entities.LateFeeLog;

namespace SchoolERP.Application.Features.Fees.Commands.Invoice.RecalculateLateFees;

public sealed class RecalculateLateFeesCommandHandler : IRequestHandler<RecalculateLateFeesCommand, Result<RecalculateLateFeesResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentTenantService _tenant;
    private readonly ICurrentBranchService _branch;

    public RecalculateLateFeesCommandHandler(
        IApplicationDbContext db,
        ICurrentTenantService tenant,
        ICurrentBranchService branch)
    {
        _db = db;
        _tenant = tenant;
        _branch = branch;
    }

    public async Task<Result<RecalculateLateFeesResult>> Handle(RecalculateLateFeesCommand request, CancellationToken ct)
    {
        var scope = FeeScopeGuard.RequireBranch(_tenant, _branch);
        if (scope.IsFailure) return scope.Error!;
        var (tenantId, branchId) = scope.Value;

        var asOf = DateTime.UtcNow;

        IQueryable<InvoiceEntity> q = _db.Set<InvoiceEntity>()
            .Include(i => i.Lines)
            .Where(i => i.TenantId == tenantId
                     && i.BranchId == branchId
                     && i.DeletedAt == null
                     && i.Status != InvoiceStatus.Cancelled
                     && i.Status != InvoiceStatus.Paid);

        if (request.Request.InvoiceId.HasValue)
            q = q.Where(i => i.Id == request.Request.InvoiceId.Value);

        if (request.Request.AcademicYearId.HasValue)
            q = q.Where(i => i.AcademicYearId == request.Request.AcademicYearId.Value);

        var invoices = await q.ToListAsync(ct);

        if (request.Request.DryRun)
        {
            var toUpdate = invoices.Count(i => IsOverdue(i, asOf));
            return Result.Success(new RecalculateLateFeesResult(
                invoices.Count,
                toUpdate,
                invoices.Count - toUpdate,
                0m,
                true));
        }

        var updated = 0;
        var skipped = 0;
        decimal totalAdded = 0m;

        // Logs abhi ke liye commented hain:
        // var todayStart = asOf.Date;
        // var tomorrowStart = todayStart.AddDays(1);
        // var invoiceIds = invoices.Select(i => i.Id).ToList();
        // var todayLogs = await _db.Set<LateFeeLogEntity>().AsNoTracking()
        //     .Where(l => invoiceIds.Contains(l.InvoiceId)
        //              && l.CalculatedDate >= todayStart && l.CalculatedDate < tomorrowStart)
        //     .Select(l => l.InvoiceId)
        //     .ToListAsync(ct);
        // var loggedTodaySet = todayLogs.ToHashSet();

        foreach (var invoice in invoices)
        {
            if (!IsOverdue(invoice, asOf))
            {
                skipped++;
                continue;
            }

            // if (loggedTodaySet.Contains(invoice.Id))
            // {
            //     skipped++;
            //     continue;
            // }

            var beforeLateFee = invoice.LateFeeAmount;

            var input = new LateFeeInvoiceInput(
                DueDate: invoice.DueDate,
                LateFeeModeSnapshot: invoice.LateFeeModeSnapshot,
                InvoiceLateFeeTypeSnapshot: invoice.InvoiceLateFeeTypeSnapshot,
                InvoiceLateFeeValueSnapshot: invoice.InvoiceLateFeeValueSnapshot,
                InvoiceLateFeeGraceDaysSnapshot: invoice.InvoiceLateFeeGraceDaysSnapshot,
                InvoiceLateFeeCapPercentSnapshot: invoice.InvoiceLateFeeCapPercentSnapshot,
                InvoiceLateFeeSlabConfigSnapshot: invoice.InvoiceLateFeeSlabConfigSnapshot,
                InvoiceLateFeeCapBase: invoice.InvoiceLateFeeCapBase,
                Lines: invoice.Lines.Select(l => new LateFeeLineInput(
                    LineId: l.Id,
                    NetAmount: l.NetAmount,
                    LateFeeApplicable: l.LateFeeApplicable,
                    IsLateFeeLine: l.IsLateFeeLine,
                    LateFeeTypeSnapshot: l.LateFeeTypeSnapshot,
                    LateFeeValueSnapshot: l.LateFeeValueSnapshot,
                    LateFeeGraceDaysSnapshot: l.LateFeeGraceDaysSnapshot,
                    LateFeeCapPercentSnapshot: l.LateFeeCapPercentSnapshot,
                    LateFeeSlabConfigSnapshot: l.LateFeeSlabConfigSnapshot,
                    LateFeeCapBase: l.LateFeeCapBase
                )).ToList());

            var evalResult = LateFeeEngine.Evaluate(input, asOf);

            if (evalResult.Mode == "whole_invoice")
            {
                var existingWholeLine = invoice.Lines.FirstOrDefault(l =>
                    l.IsLateFeeLine && l.SourceInvoiceLineId == null);

                if (existingWholeLine is not null)
                {
                    existingWholeLine.Amount = evalResult.TotalLateFee;
                    existingWholeLine.NetAmount = evalResult.TotalLateFee;
                }
                else if (evalResult.TotalLateFee > 0)
                {
                    var fallbackHeadId = invoice.Lines.First(l => !l.IsLateFeeLine).FeeHeadId;
                    invoice.Lines.Add(new InvoiceLineEntity
                    {
                        InvoiceId = invoice.Id,
                        FeeHeadId = fallbackHeadId,
                        FeeHeadNameSnapshot = "Late Fee",
                        Amount = evalResult.TotalLateFee,
                        ConcessionApplied = 0m,
                        NetAmount = evalResult.TotalLateFee,
                        IsLateFeeLine = true,
                        SourceInvoiceLineId = null,
                        LateFeeApplicable = false,
                        LateFeeCapBase = 0m,
                        CreatedAt = DateTime.UtcNow,
                    });
                }
            }
            else if (evalResult.Mode == "per_head")
            {
                foreach (var b in evalResult.Breakdown.Where(x => x.SkippedReason is null && x.LineId.HasValue))
                {
                    var sourceLine = invoice.Lines.First(l => l.Id == b.LineId!.Value);
                    var existingLine = invoice.Lines.FirstOrDefault(l =>
                        l.IsLateFeeLine && l.SourceInvoiceLineId == sourceLine.Id);

                    if (existingLine is not null)
                    {
                        existingLine.Amount = b.CappedAmount;
                        existingLine.NetAmount = b.CappedAmount;
                    }
                    else if (b.CappedAmount > 0)
                    {
                        invoice.Lines.Add(new InvoiceLineEntity
                        {
                            InvoiceId = invoice.Id,
                            FeeHeadId = sourceLine.FeeHeadId,
                            FeeHeadNameSnapshot = $"{sourceLine.FeeHeadNameSnapshot} (Late Fee)",
                            Amount = b.CappedAmount,
                            ConcessionApplied = 0m,
                            NetAmount = b.CappedAmount,
                            IsLateFeeLine = true,
                            SourceInvoiceLineId = sourceLine.Id,
                            LateFeeApplicable = false,
                            LateFeeCapBase = 0m,
                            CreatedAt = DateTime.UtcNow,
                        });
                    }
                }
            }

            invoice.LateFeeAmount = Money.Round(invoice.Lines.Where(l => l.IsLateFeeLine).Sum(l => l.Amount));
            invoice.NetPayable = Money.Round(invoice.TotalAmount - invoice.ConcessionAmount + invoice.LateFeeAmount);
            invoice.UpdatedAt = DateTime.UtcNow;

            var delta = invoice.LateFeeAmount - beforeLateFee;
            if (delta != 0m) totalAdded += delta;

            // _db.Set<LateFeeLogEntity>().Add(new LateFeeLogEntity
            // {
            //     InvoiceId = invoice.Id,
            //     CalculatedDate = asOf,
            //     LateFeeAmount = invoice.LateFeeAmount,
            //     WaivedAmount = 0m,
            //     CreatedAt = DateTime.UtcNow,
            // });

            updated++;
        }

        if (updated > 0)
        {
            await _db.SaveChangesAsync(ct);
            // TODO (audit): await _auditWriter.LogAsync("Invoices", 0, FinancialAuditAction.Update, null, new { Updated = updated, TotalLateFeeAdded = totalAdded }, ct);
        }

        return Result.Success(new RecalculateLateFeesResult(
            invoices.Count,
            updated,
            skipped,
            totalAdded,
            false));
    }

    private static bool IsOverdue(InvoiceEntity invoice, DateTime asOf)
    {
        var outstanding = invoice.NetPayable - (invoice.PaidAmount + invoice.CreditAppliedAmount);
        return invoice.DueDate < asOf && outstanding > 0;
    }
}