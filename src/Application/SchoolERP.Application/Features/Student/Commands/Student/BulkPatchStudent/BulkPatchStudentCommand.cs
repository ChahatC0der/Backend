using MediatR;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;

namespace SchoolERP.Application.Features.Student.Commands.Student.BulkPatchStudent;

public record BulkPatchStudentCommand(BulkPatchStudentRequest Request)
    : IRequest<Result<int>>;