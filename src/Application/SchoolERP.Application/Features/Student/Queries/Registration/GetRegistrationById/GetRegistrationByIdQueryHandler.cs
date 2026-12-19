using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Features.Student.Builders;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;

namespace SchoolERP.Application.Features.Student.Queries.Registration.GetRegistrationById;

public class GetRegistrationByIdQueryHandler : IRequestHandler<GetRegistrationByIdQuery, Result<RegistrationResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentBranchService _branchService;

    public GetRegistrationByIdQueryHandler(IApplicationDbContext dbContext, ICurrentBranchService branchService)
    {
        _dbContext = dbContext;
        _branchService = branchService;
    }

    public async Task<Result<RegistrationResponse>> Handle(GetRegistrationByIdQuery query, CancellationToken ct)
    {
        var branchId = _branchService.GetBranchId();
        if (!branchId.HasValue || branchId.Value == Guid.Empty)
            return Error.Validation("Please select a branch to continue.");

        var reg = await _dbContext.Set<RegistrationEntity>()
            .AsNoTracking()
            .Include(r => r.Student)
                .ThenInclude(s => s.Family)
                    .ThenInclude(f => f!.Parents)
            .FirstOrDefaultAsync(r => r.Id == query.Id && r.BranchId == branchId.Value && !r.IsDeleted, ct);

        if (reg is null)
            return Error.NotFound("Registration", query.Id.ToString());

        return Result.Success(await ApplicantProfileBuilder.BuildRegistrationResponseAsync(_dbContext, reg, reg.Student, ct));
    }
}