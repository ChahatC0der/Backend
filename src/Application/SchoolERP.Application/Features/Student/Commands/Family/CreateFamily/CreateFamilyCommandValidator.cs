// CreateFamilyCommandValidator.cs
using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Family.CreateFamily;

public class CreateFamilyCommandValidator : AbstractValidator<CreateFamilyCommand>
{
    public CreateFamilyCommandValidator()
    {
        RuleFor(x => x.Request.FamilyUserId).GreaterThan(0).When(x => x.Request.FamilyUserId.HasValue);
    }
}