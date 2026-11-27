using FocusTimer.Core.Models;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Rules;

namespace FocusTimer.Tests;

public class RuleAndIdleTests
{
    [Fact]
    public void Process_Matching_Ignores_Case_And_Exe_Suffix()
    {
        var rule = Rule("CHROME.EXE", null);
        Assert.NotNull(DistractionRuleMatcher.Match([rule], "chrome.exe", "Cualquier título"));
        Assert.Null(DistractionRuleMatcher.Match([rule], "firefox.exe", "Cualquier título"));
    }

    [Fact]
    public void Title_Pattern_Rule_Wins_And_Is_Case_Insensitive()
    {
        var generic = Rule("chrome.exe", null);
        var specific = Rule("chrome.exe", "youtube");
        var match = DistractionRuleMatcher.Match([generic, specific], "chrome.exe", "YouTube - Google Chrome");
        Assert.Same(specific, match);
    }

    [Fact]
    public void Disabled_Rules_And_Non_Matching_Titles_Are_Ignored()
    {
        var disabled = Rule("discord.exe", null);
        disabled.Enabled = false;
        var titled = Rule("chrome.exe", "youtube");
        Assert.Null(DistractionRuleMatcher.Match([disabled], "discord.exe", "Discord"));
        Assert.Null(DistractionRuleMatcher.Match([titled], "chrome.exe", "Gmail"));
    }

    [Fact]
    public void Idle_Policy_Uses_Configurable_Threshold()
    {
        var policy = new IdlePolicy(TimeSpan.FromMinutes(5));
        Assert.False(policy.IsIdle(TimeSpan.FromMinutes(4)));
        Assert.True(policy.IsIdle(TimeSpan.FromMinutes(5)));
    }

    [Theory]
    [InlineData(SessionState.FocusRunning, true)]
    [InlineData(SessionState.FocusPaused, false)]
    [InlineData(SessionState.BreakRunning, false)]
    [InlineData(SessionState.BreakPaused, false)]
    [InlineData(SessionState.Idle, false)]
    public void Blocking_Only_Happens_During_Running_Focus(SessionState state, bool expected)
    {
        var policy = new IdlePolicy(TimeSpan.FromMinutes(5));
        Assert.Equal(expected, policy.ShouldBlock(state));
    }

    [Theory]
    [InlineData(SessionState.FocusRunning, true)]
    [InlineData(SessionState.BreakRunning, true)]
    [InlineData(SessionState.FocusPaused, false)]
    [InlineData(SessionState.Idle, false)]
    public void Tracking_Only_Happens_During_Running_Sessions(SessionState state, bool expected)
    {
        var policy = new IdlePolicy(TimeSpan.FromMinutes(5));
        Assert.Equal(expected, policy.ShouldTrack(state));
    }

    private static AppRule Rule(string process, string? titlePattern) => new()
    {
        ProcessName = process,
        TitlePattern = titlePattern,
        Enabled = true
    };
}
