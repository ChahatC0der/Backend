using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Student.BulkPatchStudent;

public class BulkPatchStudentCommandValidator : AbstractValidator<BulkPatchStudentCommand>
{
    public BulkPatchStudentCommandValidator()
    {
        RuleFor(x => x.Request.Ids).NotEmpty();
        RuleFor(x => x.Request.Status).MaximumLength(50).When(x => !string.IsNullOrEmpty(x.Request.Status));
        RuleFor(x => x.Request.FamilyId).GreaterThan(0).When(x => x.Request.FamilyId.HasValue);
        RuleFor(x => x.Request.BloodGroupId).GreaterThan(0).When(x => x.Request.BloodGroupId.HasValue);
        RuleFor(x => x.Request.NationalityId).GreaterThan(0).When(x => x.Request.NationalityId.HasValue);
    }
}