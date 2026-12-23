using MediatR;

namespace Foundry.Application.Quiz;

public record SubmitQuizCommand(
    Guid UserId,
    Guid EnrollmentId,
    Guid LessonId,
    IReadOnlyList<int> Answers) : IRequest<SubmitQuizResult>;

public record SubmitQuizResult(
    bool Passed,
    int Score,
    int Total,
    IReadOnlyList<QuizAnswerFeedback> Feedback);

public record QuizAnswerFeedback(
    Guid QuestionId,
    string Question,
    int ChosenIndex,
    int CorrectIndex,
    bool Correct,
    string Explanation);
