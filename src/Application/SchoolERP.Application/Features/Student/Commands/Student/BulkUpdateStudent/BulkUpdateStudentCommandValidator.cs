using FluentValidation;

namespace SchoolERP.Application.Features.Student.Commands.Student.BulkUpdateStudent;

public class BulkUpdateStudentCommandValidator : AbstractValidator<BulkUpdateStudentCommand>
{
    public BulkUpdateStudentCommandValidator()
    {
        RuleFor(x => x.Request.Ids).NotEmpty();
        RuleFor(x => x.Request.Status).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Request.FamilyId).GreaterThan(0).When(x => x.Request.FamilyId.HasValue);
        RuleFor(x => x.Request.BloodGroupId).GreaterThan(0).When(x => x.Request.BloodGroupId.HasValue);
        RuleFor(x => x.Request.NationalityId).GreaterThan(0).When(x => x.Request.NationalityId.HasValue);
    }
}