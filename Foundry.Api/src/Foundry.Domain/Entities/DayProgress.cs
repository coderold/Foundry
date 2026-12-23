namespace Foundry.Domain.Entities;

public sealed class DayProgress
{
    public Guid Id { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid DayId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    /// <summary>The order of the step the learner is currently on (1-based).</summary>
    public int CurrentStepOrder { get; private set; }

    /// <summary>Whether the learner has passed the quiz for this lesson.</summary>
    public bool QuizComplete { get; private set; }

    public Enrollment Enrollment { get; private set; } = null!;
    public Day Day { get; private set; } = null!;

    private DayProgress() { }

    public static DayProgress Create(Guid enrollmentId, Guid dayId)
    {
        return new DayProgress
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollmentId,
            DayId = dayId,
            StartedAt = DateTime.UtcNow,
            CurrentStepOrder = 1,
            QuizComplete = false,
            CompletedAt = null
        };
    }

    public void AdvanceToStep(int stepOrder)
    {
        if (stepOrder > CurrentStepOrder)
            CurrentStepOrder = stepOrder;
    }

    public void CompleteQuiz()
    {
        QuizComplete = true;
    }

    public void MarkComplete()
    {
        CompletedAt ??= DateTime.UtcNow;
    }

    public bool IsComplete => CompletedAt.HasValue;
}
