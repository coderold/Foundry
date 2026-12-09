using FluentValidation;

namespace Foundry.Application.Tasks;

public sealed class CompleteTaskCommandValidator : AbstractValidator<CompleteTaskCommand>
{
    public CompleteTaskCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.EnrollmentId).NotEmpty();
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.CommitSha)
            .NotEmpty()
            .Matches("^[0-9a-f]{7,40}$").WithMessage("CommitSha must be a valid git SHA (7–40 hex chars).");
        RuleFor(x => x.CommitMessage).NotEmpty();
    }
}
