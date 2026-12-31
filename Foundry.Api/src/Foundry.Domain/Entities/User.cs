namespace Foundry.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }

    /// <summary>Numeric ID returned by the GitHub OAuth API (stable across username changes).</summary>
    public long GitHubId { get; private set; }

    public string GitHubUsername { get; private set; }
    public string DisplayName { get; private set; }
    public string Email { get; private set; }

    /// <summary>
    /// IANA timezone identifier, e.g. "Asia/Manila", "America/New_York".
    /// Used to determine the learner's local calendar date for streak calculation.
    /// </summary>
    public string TimeZoneId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private User()
    {
        GitHubUsername = string.Empty;
        DisplayName = string.Empty;
        Email = string.Empty;
        TimeZoneId = string.Empty;
    }

    public static User Create(long gitHubId, string gitHubUsername, string displayName, string email, string timeZoneId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gitHubId);
        ArgumentException.ThrowIfNullOrWhiteSpace(gitHubUsername);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException($"Invalid timezone identifier '{timeZoneId}'.", nameof(timeZoneId));

        return new User
        {
            Id = Guid.NewGuid(),
            GitHubId = gitHubId,
            GitHubUsername = gitHubUsername,
            DisplayName = displayName,
            Email = email,
            TimeZoneId = timeZoneId,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateProfile(string displayName, string timeZoneId, string? gitHubUsername = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw new ArgumentException($"Invalid timezone identifier '{timeZoneId}'.", nameof(timeZoneId));

        DisplayName = displayName;
        TimeZoneId = timeZoneId;
        if (!string.IsNullOrWhiteSpace(gitHubUsername))
            GitHubUsername = gitHubUsername;
    }
}
