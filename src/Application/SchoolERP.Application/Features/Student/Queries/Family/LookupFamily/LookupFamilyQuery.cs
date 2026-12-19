using MediatR;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;

namespace SchoolERP.Application.Features.Student.Queries.Family.LookupFamily;

public record LookupFamilyQuery(string? Mobile, string? Query) : IRequest<Result<List<FamilyLookupResponse>>>;