namespace Foundry.Domain.Entities;

public sealed class QuizAttempt
{
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid DayId { get; private set; }

    /// <summary>JSON array of chosen answer indices, one per question in order.</summary>
    public string AnswersJson { get; private set; }

    public bool Passed { get; private set; }
    public DateTimeOffset AttemptedAtUtc { get; private set; }

    public Enrollment Enrollment { get; private set; } = null!;
    public Day Day { get; private set; } = null!;

    private QuizAttempt() { AnswersJson = string.Empty; }

    public static QuizAttempt Create(
        Guid enrollmentId,
        Guid dayId,
        int[] answers,
        bool passed)
    {
        return new QuizAttempt
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            DayId = dayId,
            AnswersJson = System.Text.Json.JsonSerializer.Serialize(answers),
            Passed = passed,
            AttemptedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
