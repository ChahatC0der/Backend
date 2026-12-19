using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Parent.CreateParent;

public class CreateParentCommandValidator : AbstractValidator<CreateParentCommand>
{
    private static readonly string[] AllowedTypes = { "father", "mother", "guardian", "other" };

    public CreateParentCommandValidator()
    {
        RuleFor(x => x.Request.FamilyId).GreaterThan(0);

        RuleFor(x => x.Request.ParentType)
            .NotEmpty()
            .MaximumLength(20)
            .Must(t => AllowedTypes.Contains(t.Trim().ToLowerInvariant()))
            .WithMessage("ParentType must be father, mother, guardian, or other.");

        RuleFor(x => x.Request.FirstName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Request.LastName).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.LastName));
        RuleFor(x => x.Request.Mobile).MaximumLength(20).When(x => !string.IsNullOrEmpty(x.Request.Mobile));
        RuleFor(x => x.Request.Email).EmailAddress().MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.Email));
        RuleFor(x => x.Request.Occupation).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.Occupation));
        RuleFor(x => x.Request.StaffId).GreaterThan(0).When(x => x.Request.StaffId.HasValue);
    }
}