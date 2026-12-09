using FluentValidation;

namespace Foundry.Application.Timeline;

public sealed class GetTimelineQueryValidator : AbstractValidator<GetTimelineQuery>
{
    public GetTimelineQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CurriculumId).NotEmpty();
    }
}
