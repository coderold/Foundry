using System.Text.Json;
using System.Text.RegularExpressions;

namespace Foundry.Application.Verification.Strategies;

internal static class VerificationStrategyHelpers
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    public static T? TryDeserialize<T>(string configJson) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(configJson, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string NormalizePath(string path) =>
        path.Replace('\\', '/').TrimStart('.', '/');

    public static bool TryGetFileContent(
        IReadOnlyDictionary<string, string> fileContents,
        string requestedPath,
        out string content)
    {
        if (fileContents.TryGetValue(requestedPath, out var exact))
        {
            content = exact;
            return true;
        }

        var normalizedTarget = NormalizePath(requestedPath);
        foreach (var (key, value) in fileContents)
        {
            if (string.Equals(NormalizePath(key), normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                content = value;
                return true;
            }
        }

        content = string.Empty;
        return false;
    }

    public static (bool TimedOut, bool Matched) TryRegexMatch(
        string input,
        string pattern,
        bool caseInsensitive)
    {
        var options = RegexOptions.Multiline |
            (caseInsensitive ? RegexOptions.IgnoreCase : RegexOptions.None);
        try
        {
            return (false, Regex.IsMatch(input, pattern, options, RegexTimeout));
        }
        catch (RegexMatchTimeoutException)
        {
            return (true, false);
        }
    }
}
