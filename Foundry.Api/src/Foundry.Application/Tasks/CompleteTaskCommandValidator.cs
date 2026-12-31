using FluentValidation;

namespace Foundry.Application.Tasks;

public sealed class CompleteTaskCommandValidator : AbstractValidator<CompleteTaskCommand>
{
    public CompleteTaskCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.EnrollmentId).NotEmpty();
        RuleFor(x => x.StepId).NotEmpty();
        RuleFor(x => x.CommitSha)
            .NotEmpty()
            .Matches("^[0-9a-fA-F]{7,40}$").WithMessage("CommitSha must be a valid git SHA (7–40 hex chars).");
        RuleFor(x => x.CommitMessage)
            .NotEmpty()
            .MaximumLength(500);
        RuleFor(x => x.CommandOutput)
            .MaximumLength(256_000)
            .When(x => x.CommandOutput is not null);
        RuleFor(x => x.FileContents)
            .Must(fc => fc is null || fc.Count <= 50)
            .WithMessage("Too many files submitted (max 50).")
            .Must(fc => fc is null || fc.Values.All(v => v is null || v.Length <= 2_000_000))
            .WithMessage("Submitted file content exceeds maximum size.");
    }
}
