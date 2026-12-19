using FluentValidation;
using SchoolERP.Application.Features.Student.DTOs;

namespace SchoolERP.Application.Features.Student.Commands.Admission.CreateAdmission;

public class CreateAdmissionCommandValidator : AbstractValidator<CreateAdmissionCommand>
{
    private static readonly string[] AllowedParentTypes = { "father", "mother", "guardian", "other" };

    public CreateAdmissionCommandValidator()
    {
        RuleFor(x => x.Request.AcademicYearId).GreaterThan(0);
        RuleFor(x => x.Request.ClassId).GreaterThan(0);
        RuleFor(x => x.Request.SectionId).GreaterThan(0);

        When(x => !x.Request.RegistrationId.HasValue, () =>
        {
            RuleFor(x => x.Request.FirstName).NotEmpty().MaximumLength(255);
            RuleFor(x => x.Request.DateOfBirth).NotNull();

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
                    .WithMessage("Duplicate mobile numbers are not allowed across parents.");

                RuleForEach(x => x.Request.Parents).ChildRules(p =>
                {
                    p.RuleFor(x => x.ParentType)
                        .NotEmpty()
                        .Must(t => AllowedParentTypes.Contains(t.Trim().ToLowerInvariant()))
                        .WithMessage("ParentType must be father, mother, guardian, or other.");
                    p.RuleFor(x => x.FirstName).NotEmpty().MaximumLength(255);
                    p.RuleFor(x => x.Mobile).MaximumLength(20).When(x => !string.IsNullOrEmpty(x.Mobile));
                    p.RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
                });
            });

            When(x => x.Request.FamilyId.HasValue, () =>
            {
                RuleFor(x => x.Request.FamilyId!.Value).GreaterThan(0);
            });
        });
    }

    private static int CountByType(List<RegistrationParentInput>? parents, string type) =>
        parents?.Count(p => p.ParentType?.Trim().ToLowerInvariant() == type) ?? 0;

    private static bool HaveUniqueMobiles(List<RegistrationParentInput>? parents)
    {
        if (parents is null) return true;
        var mobiles = parents
            .Select(p => p.Mobile?.Trim())
            .Where(m => !string.IsNullOrEmpty(m))
            .ToList();
        return mobiles.Count == mobiles.Distinct(StringComparer.OrdinalIgnoreCase).Count();
    }
}