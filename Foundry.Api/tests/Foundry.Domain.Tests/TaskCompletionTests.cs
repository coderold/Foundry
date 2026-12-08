using Foundry.Domain.Entities;
using Foundry.Domain.Exceptions;

namespace Foundry.Domain.Tests;

public class TaskCompletionTests
{
    [Fact]
    public void Create_HappyPath_ReturnsCompletion()
    {
        var completion = TaskCompletion.Create(
            enrollmentId: Guid.NewGuid(),
            learningTaskId: Guid.NewGuid(),
            commitSha: "abc1234",
            commitMessage: "feat(domain): add User entity",
            timeZoneId: "Asia/Manila",
            alreadyCompleted: false);

        Assert.Equal("abc1234", completion.CommitSha);
        Assert.Equal("Asia/Manila", completion.TimeZoneId);
        Assert.NotEqual(Guid.Empty, completion.Id);
    }

    [Fact]
    public void Create_AlreadyCompleted_ThrowsTaskAlreadyCompletedException()
    {
        Assert.Throws<TaskAlreadyCompletedException>(() =>
            TaskCompletion.Create(
                Guid.NewGuid(), Guid.NewGuid(),
                "abc1234", "feat: something",
                "UTC", alreadyCompleted: true));
    }

    [Fact]
    public void Create_EmptyCommitSha_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            TaskCompletion.Create(
                Guid.NewGuid(), Guid.NewGuid(),
                commitSha: "",
                commitMessage: "feat: something",
                timeZoneId: "UTC",
                alreadyCompleted: false));
    }
}
