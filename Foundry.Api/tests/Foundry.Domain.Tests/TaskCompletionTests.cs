using Foundry.Domain.Entities;

namespace Foundry.Domain.Tests;

public class StepCompletionTests
{
    [Fact]
    public void Create_ValidInputs_CreatesCompletion()
    {
        var completion = StepCompletion.Create(
            Guid.NewGuid(), Guid.NewGuid(),
            "abc1234", "feat(console): add Event class", "UTC");

        Assert.NotEqual(Guid.Empty, completion.Id);
        Assert.Equal("abc1234", completion.CommitSha);
    }

    [Fact]
    public void Create_EmptyCommitSha_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            StepCompletion.Create(
                Guid.NewGuid(), Guid.NewGuid(),
                "", "feat(console): add Event class", "UTC"));
    }

    [Fact]
    public void Create_EmptyTimeZoneId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            StepCompletion.Create(
                Guid.NewGuid(), Guid.NewGuid(),
                "abc1234", "feat(console): add Event class", ""));
    }
}
