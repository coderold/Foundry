using FluentValidation;

namespace Foundry.Application.Enrollments;

public sealed class EnrollInCurriculumCommandValidator : AbstractValidator<EnrollInCurriculumCommand>
{
    public EnrollInCurriculumCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CurriculumId).NotEmpty();
    }
}
