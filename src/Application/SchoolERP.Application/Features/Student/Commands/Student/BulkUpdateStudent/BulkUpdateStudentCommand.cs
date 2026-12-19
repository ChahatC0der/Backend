using MediatR;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;

namespace SchoolERP.Application.Features.Student.Commands.Student.BulkUpdateStudent;

public record BulkUpdateStudentCommand(BulkUpdateStudentRequest Request)
    : IRequest<Result<int>>;