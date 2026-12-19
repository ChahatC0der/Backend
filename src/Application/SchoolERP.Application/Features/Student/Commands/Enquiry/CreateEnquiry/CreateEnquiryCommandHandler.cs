using Mapster;
using MediatR;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using EnquiryEntity = SchoolERP.Domain.Student.Enquiry.Entities.Enquiry;

namespace SchoolERP.Application.Features.Student.Commands.Enquiry.CreateEnquiry;

public class CreateEnquiryCommandHandler : IRequestHandler<CreateEnquiryCommand, Result<EnquiryResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;
    private readonly ICurrentTenantService _tenantService;

    public CreateEnquiryCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentBranchService branchService,
        ICurrentTenantService tenantService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
        _tenantService = tenantService;
    }

    public async Task<Result<EnquiryResponse>> Handle(CreateEnquiryCommand command, CancellationToken ct)
    {
        var req = command.Request;
        var branchId = _branchService.GetBranchId();
        var tenantId = _tenantService.GetTenantId();

        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var now = DateTime.UtcNow;
        var enquiry = req.Adapt<EnquiryEntity>();
        enquiry.TenantId = tenantId;
        enquiry.BranchId = branchId.Value;
        enquiry.EnquiryDate = now;
        enquiry.Status = "new";
        enquiry.CreatedAt = now;
        enquiry.UpdatedAt = now;

        _dbContext.Set<EnquiryEntity>().Add(enquiry);
        await _dbContext.SaveChangesAsync(ct);

        return Result.Success(enquiry.Adapt<EnquiryResponse>());
    }
}