using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Commands.Registration.RestoreRegistration;

public class RestoreRegistrationCommandHandler : IRequestHandler<RestoreRegistrationCommand, Result<bool>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public RestoreRegistrationCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<bool>> Handle(RestoreRegistrationCommand command, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var reg = await _dbContext.Set<RegistrationEntity>()
            .IgnoreQueryFilters()
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == command.Id && r.BranchId == branchId.Value && r.IsDeleted, ct);

        if (reg is null)
            return Error.NotFound("Registration", command.Id.ToString());

        var now = DateTime.UtcNow;
        reg.IsDeleted = false;
        reg.DeletedAt = null;
        reg.UpdatedAt = now;

        if (reg.Student is not null && reg.Student.IsDeleted)
        {
            reg.Student.IsDeleted = false;
            reg.Student.DeletedAt = null;
            reg.Student.UpdatedAt = now;
        }

        return Result.Success(true);
    }
}