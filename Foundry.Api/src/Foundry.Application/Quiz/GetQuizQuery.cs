using MediatR;
using System.Text.Json;

namespace Foundry.Application.Quiz;

public record GetQuizQuery(Guid UserId, Guid EnrollmentId, Guid LessonId)
    : IRequest<GetQuizResult>;

public record GetQuizResult(
    Guid LessonId,
    string LessonTitle,
    bool AlreadyPassed,
    IReadOnlyList<QuizQuestionDto> Questions);

public record QuizQuestionDto(
    Guid Id,
    string Question,
    IReadOnlyList<string> Options,
    int Order);
    // Note: CorrectIndex is intentionally omitted — never send it to the client
