using FluentAssertions;

namespace Receipt.Tests;

public sealed class ScaffoldSmokeTests
{
    [Fact]
    public void TestRunnerIsWired()
    {
        true.Should().BeTrue();
    }
}
