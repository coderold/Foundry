namespace Foundry.Domain.Entities;

public sealed class QuizQuestion
{
    public Guid Id { get; private set; }
    public Guid DayId { get; private set; }

    /// <summary>The question text (markdown supported).</summary>
    public string Question { get; private set; }

    /// <summary>JSON array of option strings, e.g. ["Option A","Option B","Option C","Option D"]</summary>
    public string OptionsJson { get; private set; }

    /// <summary>Zero-based index of the correct option in OptionsJson.</summary>
    public int CorrectIndex { get; private set; }

    /// <summary>Explanation shown after the learner answers — correct or not.</summary>
    public string Explanation { get; private set; }

    public int Order { get; private set; }

    public Day Day { get; private set; } = null!;

    private QuizQuestion()
    {
        Question = string.Empty;
        OptionsJson = string.Empty;
        Explanation = string.Empty;
    }

    public static QuizQuestion Create(
        Guid dayId,
        string question,
        string[] options,
        int correctIndex,
        string explanation,
        int order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        ArgumentException.ThrowIfNullOrWhiteSpace(explanation);
        if (options.Length < 2) throw new ArgumentException("At least 2 options required.");
        if (correctIndex < 0 || correctIndex >= options.Length)
            throw new ArgumentOutOfRangeException(nameof(correctIndex));
        if (order < 1) throw new ArgumentOutOfRangeException(nameof(order), "Order must be >= 1.");

        return new QuizQuestion
        {
            Id = Guid.NewGuid(),
            DayId = dayId,
            Question = question,
            OptionsJson = System.Text.Json.JsonSerializer.Serialize(options),
            CorrectIndex = correctIndex,
            Explanation = explanation,
            Order = order
        };
    }
}
