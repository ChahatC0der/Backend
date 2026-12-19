// UpdateFamilyCommandValidator.cs
using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Family.UpdateFamily;

public class UpdateFamilyCommandValidator : AbstractValidator<UpdateFamilyCommand>
{
    public UpdateFamilyCommandValidator()
    {
        RuleFor(x => x.Request.Id).GreaterThan(0);
        RuleFor(x => x.Request.FamilyUserId).GreaterThan(0).When(x => x.Request.FamilyUserId.HasValue);
    }
}