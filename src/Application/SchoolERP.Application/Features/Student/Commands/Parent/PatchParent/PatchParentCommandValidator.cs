using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Parent.PatchParent;

public class PatchParentCommandValidator : AbstractValidator<PatchParentCommand>
{
    private static readonly string[] AllowedTypes = { "father", "mother", "guardian", "other" };

    public PatchParentCommandValidator()
    {
        RuleFor(x => x.Request.Id).GreaterThan(0);

        RuleFor(x => x.Request.ParentType)
            .MaximumLength(20)
            .Must(t => AllowedTypes.Contains(t!.Trim().ToLowerInvariant()))
            .WithMessage("ParentType must be father, mother, guardian, or other.")
            .When(x => !string.IsNullOrWhiteSpace(x.Request.ParentType));

        RuleFor(x => x.Request.FirstName).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.FirstName));
        RuleFor(x => x.Request.LastName).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.LastName));
        RuleFor(x => x.Request.Mobile).MaximumLength(20).When(x => !string.IsNullOrEmpty(x.Request.Mobile));
        RuleFor(x => x.Request.Email).EmailAddress().MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.Email));
        RuleFor(x => x.Request.Occupation).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Request.Occupation));
        RuleFor(x => x.Request.StaffId).GreaterThan(0).When(x => x.Request.StaffId.HasValue);
    }
}