using System;
using System.IO;
using System.Threading.Tasks;
using PtuneSync.Infrastructure;

namespace PtuneSync.Infrastructure
{
    public static class FileUtils
    {
        /// <summary>
        /// File.Move with exponential-backoff retries on IOException / UnauthorizedAccessException.
        /// </summary>
        /// <remarks>
        /// The destination (status.json etc.) is polled by other processes and briefly scanned by
        /// indexers or antivirus. 6 attempts wait 100+200+400+800+1600 ms (about 3 s) in total,
        /// where the old 3 x 100 ms window once ran out and left a stale "running" status.
        /// </remarks>
        public static async Task MoveWithRetryAsync(string sourceFile, string destFile, bool overwrite = true, int maxRetry = 6, int delayMs = 100)
        {
            for (int attempt = 1; attempt <= maxRetry; attempt++)
            {
                try
                {
                    File.Move(sourceFile, destFile, overwrite);
                    return;
                }
                catch (IOException ex) when (attempt < maxRetry)
                {
                    var wait = RetryBackoff.DelayMs(attempt, delayMs);
                    AppLog.Debug("[FileUtils] Move retry {0}/{1} wait={2}ms: {3}", attempt, maxRetry, wait, ex.Message);
                    await Task.Delay(wait);
                }
                catch (UnauthorizedAccessException ex) when (attempt < maxRetry)
                {
                    var wait = RetryBackoff.DelayMs(attempt, delayMs);
                    AppLog.Debug("[FileUtils] Unauthorized retry {0}/{1} wait={2}ms: {3}", attempt, maxRetry, wait, ex.Message);
                    await Task.Delay(wait);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new IOException($"MoveWithRetryAsync failed after {maxRetry} attempts: {sourceFile} -> {destFile}", ex);
                }
            }

            throw new IOException($"MoveWithRetryAsync failed after {maxRetry} attempts: {sourceFile} -> {destFile}");
        }
    }
}
