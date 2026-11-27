using FocusTimer.Core.Models;

namespace FocusTimer.Core.Rules;

public static class DistractionRuleMatcher
{
    public static AppRule? Match(IEnumerable<AppRule> rules, string processName, string windowTitle)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return null;
        }

        var matches = rules
            .Where(rule => rule.Enabled)
            .Where(rule => string.Equals(Normalize(rule.ProcessName), Normalize(processName), StringComparison.OrdinalIgnoreCase))
            .Where(rule => string.IsNullOrWhiteSpace(rule.TitlePattern)
                || windowTitle.Contains(rule.TitlePattern!, StringComparison.OrdinalIgnoreCase));

        return matches
            .OrderByDescending(rule => rule.TitlePattern is { Length: > 0 })
            .ThenByDescending(rule => rule.TitlePattern?.Length ?? 0)
            .FirstOrDefault();
    }

    private static string Normalize(string processName) =>
        processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? processName[..^4]
            : processName;
}
