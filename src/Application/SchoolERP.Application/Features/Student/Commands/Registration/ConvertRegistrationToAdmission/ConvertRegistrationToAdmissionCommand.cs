using MediatR;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Domain.Shared.Results;

namespace SchoolERP.Application.Features.Student.Commands.Registration.ConvertRegistrationToAdmission;

public record ConvertRegistrationToAdmissionCommand(ConvertRegistrationToAdmissionRequest Request)
    : IRequest<Result<AdmissionResponse>>;