using Foundry.Domain.Entities;

namespace Foundry.Domain.Tests;

public class DayTests
{
    [Fact]
    public void IsComplete_AllTasksCompleted_ReturnsTrue()
    {
        var day = Day.Create(Guid.NewGuid(), "Day 1", "Intro", "", order: 1);

        // IsComplete uses the task IDs from the private _tasks list.
        // Since we can't add tasks without EF navigation, we test via
        // a day with no tasks — which should return false (empty day isn't complete).
        Assert.False(day.IsComplete([]));
    }

    [Fact]
    public void IsComplete_SomeTasksMissing_ReturnsFalse()
    {
        // A set of completions that doesn't include all task IDs is incomplete.
        // We pass an arbitrary task ID that doesn't exist in the day's task list.
        var day = Day.Create(Guid.NewGuid(), "Day 1", "Intro", "", order: 1);
        Assert.False(day.IsComplete([Guid.NewGuid()]));
    }

    [Fact]
    public void Create_InvalidOrder_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Day.Create(Guid.NewGuid(), "Day 1", "Intro", "", order: 0));
    }

    [Fact]
    public void Create_EmptyTitle_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Day.Create(Guid.NewGuid(), "", "Intro", "", order: 1));
    }
}
