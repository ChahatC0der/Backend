using FluentValidation;
using SchoolERP.Application.Features.Student.DTOs;

namespace SchoolERP.Application.Features.Student.Commands.Registration.CreateRegistration;

public class CreateRegistrationCommandValidator : AbstractValidator<CreateRegistrationCommand>
{
    private static readonly string[] AllowedParentTypes = { "father", "mother", "guardian", "other" };

    public CreateRegistrationCommandValidator()
    {
        RuleFor(x => x.Request.AcademicYearId).GreaterThan(0);
        RuleFor(x => x.Request.ClassId).GreaterThan(0);
        RuleFor(x => x.Request.FirstName).NotEmpty().MaximumLength(255);

        When(x => !x.Request.FamilyId.HasValue, () =>
        {
            RuleFor(x => x.Request.Parents)
                .NotEmpty()
                .WithMessage("At least one parent is required when FamilyId is not provided.");

            RuleFor(x => x.Request.Parents)
                .Must(p => CountByType(p, "father") <= 1)
                .WithMessage("Only one father is allowed per family.");

            RuleFor(x => x.Request.Parents)
                .Must(p => CountByType(p, "mother") <= 1)
                .WithMessage("Only one mother is allowed per family.");

            RuleFor(x => x.Request.Parents)
                .Must(p => CountByType(p, "guardian") <= 2)
                .WithMessage("At most two guardians are allowed per family. Use 'other' for additional contacts.");

            RuleFor(x => x.Request.Parents)
                .Must(HaveUniqueMobiles)
                .WithMessage("Each parent must have a unique mobile number.");

            RuleFor(x => x.Request.Parents)
                .Must(HasPrimaryMobile)
                .WithMessage("Primary parent mobile number is required.");

            RuleForEach(x => x.Request.Parents).ChildRules(p =>
            {
                p.RuleFor(x => x.ParentType)
                    .NotEmpty()
                    .Must(t => !string.IsNullOrWhiteSpace(t) && AllowedParentTypes.Contains(t.Trim().ToLowerInvariant()))
                    .WithMessage("ParentType must be father, mother, guardian, or other.");
                p.RuleFor(x => x.FirstName).NotEmpty().MaximumLength(255);
                p.RuleFor(x => x.LastName).MaximumLength(255).When(x => !string.IsNullOrEmpty(x.LastName));
                p.RuleFor(x => x.Mobile).MaximumLength(20).When(x => !string.IsNullOrEmpty(x.Mobile));
                p.RuleFor(x => x.Email).EmailAddress().MaximumLength(255).When(x => !string.IsNullOrEmpty(x.Email));
            });
        });

        When(x => x.Request.FamilyId.HasValue, () =>
        {
            RuleFor(x => x.Request.FamilyId!.Value).GreaterThan(0);
        });
    }

    private static int CountByType(List<RegistrationParentInput>? parents, string type) =>
        parents?.Count(p => !string.IsNullOrWhiteSpace(p.ParentType)
                         && p.ParentType.Trim().Equals(type, StringComparison.OrdinalIgnoreCase)) ?? 0;

    private static bool HaveUniqueMobiles(List<RegistrationParentInput>? parents)
    {
        if (parents is null || parents.Count == 0) return true;
        var mobiles = parents
            .Where(p => !string.IsNullOrWhiteSpace(p.Mobile))
            .Select(p => p.Mobile!.Trim())
            .ToList();
        return mobiles.Count == mobiles.Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }

    private static bool HasPrimaryMobile(List<RegistrationParentInput>? parents)
    {
        if (parents is null || parents.Count == 0) return true;
        var primary = parents.FirstOrDefault(p => p.IsPrimary) ?? parents[0];
        return !string.IsNullOrWhiteSpace(primary.Mobile);
    }
}