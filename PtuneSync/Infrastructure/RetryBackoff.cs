using System;

namespace PtuneSync.Infrastructure;

/// <summary>
/// Exponential delays between file retries.
/// </summary>
public static class RetryBackoff
{
    /// <summary>
    /// Delay before retry number <paramref name="retry"/> (1-based): base, 2x base, 4x base, ...
    /// </summary>
    public static int DelayMs(int retry, int baseDelayMs)
    {
        if (retry < 1 || baseDelayMs <= 0)
        {
            return 0;
        }

        // Cap the shift so a large retry count cannot overflow.
        var shift = Math.Min(retry - 1, 10);
        return baseDelayMs << shift;
    }
}
