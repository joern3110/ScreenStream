using ScreenStream.Core.Networking;

namespace ScreenStream.Tests;

public sealed class ReconnectDelayStrategyTests
{
    [Fact]
    public void Sequence_ReturnsExpectedBackoff()
    {
        var delays = ReconnectDelayStrategy.Sequence();

        Assert.Equal([1, 2, 5, 10], delays.Select(x => (int)x.TotalSeconds).ToArray());
    }
}
