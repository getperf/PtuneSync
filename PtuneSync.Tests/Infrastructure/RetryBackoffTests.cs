using System.Linq;
using PtuneSync.Infrastructure;

namespace PtuneSync.Tests.Infrastructure;

public class RetryBackoffTests
{
    [Fact]
    public void DelayMs_DoublesFromBase()
    {
        var delays = Enumerable.Range(1, 5).Select(retry => RetryBackoff.DelayMs(retry, 100)).ToArray();

        Assert.Equal(new[] { 100, 200, 400, 800, 1600 }, delays);
    }

    [Fact]
    public void DelayMs_DefaultMoveRetries_WaitAboutThreeSeconds()
    {
        // MoveWithRetryAsync defaults: 6 attempts, so 5 waits before giving up.
        var total = Enumerable.Range(1, 5).Sum(retry => RetryBackoff.DelayMs(retry, 100));

        Assert.Equal(3100, total);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 0)]
    [InlineData(-1, 100)]
    public void DelayMs_InvalidInput_ReturnsZero(int retry, int baseDelayMs)
    {
        Assert.Equal(0, RetryBackoff.DelayMs(retry, baseDelayMs));
    }

    [Fact]
    public void DelayMs_LargeRetry_IsCapped()
    {
        Assert.Equal(100 << 10, RetryBackoff.DelayMs(50, 100));
    }
}
