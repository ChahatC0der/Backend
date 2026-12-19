using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Domain.Shared.Results;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Commands.Registration.DeleteRegistration;

public class DeleteRegistrationCommandHandler : IRequestHandler<DeleteRegistrationCommand, Result<bool>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public DeleteRegistrationCommandHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<bool>> Handle(DeleteRegistrationCommand command, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var reg = await _dbContext.Set<RegistrationEntity>()
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == command.Id && r.BranchId == branchId.Value && !r.IsDeleted, ct);

        if (reg is null)
            return Error.NotFound("Registration", command.Id.ToString());

        if (reg.Status == "converted")
            return Error.Conflict("Cannot delete a registration that has already been converted to admission.");

        var now = DateTime.UtcNow;
        reg.IsDeleted = true;
        reg.DeletedAt = now;
        reg.UpdatedAt = now;

        if (reg.Student is not null && reg.Student.Status == "registered")
        {
            reg.Student.IsDeleted = true;
            reg.Student.DeletedAt = now;
            reg.Student.UpdatedAt = now;
        }

        return Result.Success(true);
    }
}