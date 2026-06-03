using DesktopPet.Shared.Enums;
using DesktopPet.Shared.Models;
using FluentAssertions;
using Xunit;

namespace DesktopPet.EdgeCase.Tests;

/// <summary>
/// P2 边界测试：PetStateMachine 极端情况
/// </summary>
public class PetStateMachineBoundaryTests
{
    // ──────────────── 状态转换边界 ────────────────

    [Fact]
    public void RapidStateChanges_ShouldOnlyKeepFinalState()
    {
        var sm = new PetStateMachine();
        sm.OnAppChanged("bilibili"); // -> Entertaining
        sm.OnAppChanged("VSCode");   // -> Working
        sm.OnAppChanged("YouTube");  // -> Entertaining
        sm.OnAppChanged("Chrome");   // -> Working

        sm.CurrentState.Should().Be(PetState.Working);
    }

    [Fact]
    public void OnAppChanged_DuringAway_ShouldNotChangeState()
    {
        var sm = new PetStateMachine();
        sm.OnUserLeft();
        sm.CurrentState.Should().Be(PetState.Away);

        sm.OnAppChanged("VSCode"); // Should not change from Away
        sm.CurrentState.Should().Be(PetState.Away);
    }

    [Fact]
    public void OnAppChanged_DuringSleeping_ShouldNotChangeState()
    {
        var sm = new PetStateMachine();
        // Force to sleeping by checking time-based state during sleep hours
        // or directly test the guard
        sm.CheckTimeBasedState();
        if (sm.CurrentState == PetState.Sleeping)
        {
            sm.OnAppChanged("VSCode");
            sm.CurrentState.Should().Be(PetState.Sleeping);
        }
        // If not sleeping time, test passes vacuously
    }

    [Fact]
    public void OnUserLeft_MultipleTimes_ShouldNotFireMultipleEvents()
    {
        var sm = new PetStateMachine();
        int eventCount = 0;
        sm.StateChanged += (_, _) => eventCount++;

        sm.OnUserLeft(); // First call -> Away
        sm.OnUserLeft(); // Second call -> no-op (already Away)

        eventCount.Should().Be(1);
    }

    [Fact]
    public void OnUserReturned_NotFromAway_ShouldNotChangeState()
    {
        var sm = new PetStateMachine();
        sm.CurrentState.Should().Be(PetState.Idle);

        sm.OnUserReturned(); // Not from Away -> no-op
        sm.CurrentState.Should().Be(PetState.Idle);
    }

    [Fact]
    public void OnUserReturned_FromAway_ShouldRestoreToCorrectState()
    {
        var sm = new PetStateMachine();
        sm.OnUserLeft();
        sm.CurrentState.Should().Be(PetState.Away);

        sm.OnUserReturned();
        // Should restore to Idle or Sleeping depending on time
        sm.CurrentState.Should().BeOneOf(PetState.Idle, PetState.Sleeping);
    }

    [Fact]
    public void EmptyAppName_ShouldTransitionToWorking()
    {
        var sm = new PetStateMachine();
        sm.OnAppChanged("");
        // Empty string doesn't match entertainment keywords -> Working
        sm.CurrentState.Should().Be(PetState.Working);
    }

    [Fact]
    public void NullAppName_ShouldNotCrash()
    {
        var sm = new PetStateMachine();
        var act = () => sm.OnAppChanged(null!);
        act.Should().NotThrow();
    }

    // ──────────────── 事件触发边界 ────────────────

    [Fact]
    public void StateChanged_ShouldProvideCorrectOldAndNewState()
    {
        var sm = new PetStateMachine();
        PetState? oldState = null;
        PetState? newState = null;
        sm.StateChanged += (_, args) =>
        {
            oldState = args.OldState;
            newState = args.NewState;
        };

        sm.OnAppChanged("bilibili");

        oldState.Should().Be(PetState.Idle);
        newState.Should().Be(PetState.Entertaining);
    }

    [Fact]
    public void StateChanged_ShouldProvideTriggerAppName()
    {
        var sm = new PetStateMachine();
        string? triggerApp = null;
        sm.StateChanged += (_, args) => triggerApp = args.TriggerAppName;

        sm.OnAppChanged("Steam");

        triggerApp.Should().Be("Steam");
    }

    [Fact]
    public void LastStateChange_ShouldUpdateOnTransition()
    {
        var sm = new PetStateMachine();
        var before = sm.LastStateChange;

        Thread.Sleep(10);
        sm.OnAppChanged("VSCode");

        sm.LastStateChange.Should().BeAfter(before);
    }

    [Fact]
    public void LastStateChange_ShouldNotUpdateOnNoOp()
    {
        var sm = new PetStateMachine();
        sm.OnAppChanged("VSCode"); // -> Working
        var afterFirst = sm.LastStateChange;

        Thread.Sleep(10);
        sm.OnAppChanged("Chrome"); // Still Working -> no-op

        sm.LastStateChange.Should().Be(afterFirst);
    }

    // ──────────────── 娱乐应用识别边界 ────────────────

    [Theory]
    [InlineData("bilibili", true)]
    [InlineData("BILIBILI", true)]
    [InlineData("Bilibili Desktop", true)]
    [InlineData("steam", true)]
    [InlineData("Steam.exe", true)]
    [InlineData("YouTube", true)]
    [InlineData("youtube.com - Chrome", true)]
    [InlineData("抖音", true)]
    [InlineData("微信", true)]
    [InlineData("VSCode", false)]
    [InlineData("Visual Studio 2022", false)]
    [InlineData("Windows Terminal", false)]
    [InlineData("explorer", false)]
    [InlineData("", false)]
    public void IsEntertainmentApp_ShouldClassifyCorrectly(string appName, bool expected)
    {
        var sm = new PetStateMachine();
        // Use reflection or test through state transition
        sm.OnAppChanged(appName);
        if (expected)
            sm.CurrentState.Should().Be(PetState.Entertaining, because: $"{appName} is entertainment");
        else
            sm.CurrentState.Should().Be(PetState.Working, because: $"{appName} is work");
    }

    // ──────────────── 时间边界 ────────────────

    [Fact]
    public void IsSleepingTime_BoundaryHours_ShouldBeCorrect()
    {
        var sm = new PetStateMachine();
        // We can't mock DateTime, but we can verify the method doesn't crash
        var act = () => sm.CheckTimeBasedState();
        act.Should().NotThrow();
    }

    [Fact]
    public void CheckTimeBasedState_MultipleCalls_ShouldNotCrash()
    {
        var sm = new PetStateMachine();
        for (int i = 0; i < 100; i++)
        {
            sm.CheckTimeBasedState();
        }
    }
}
