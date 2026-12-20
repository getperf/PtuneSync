using System;

namespace PtuneSync.Protocol;

/// <summary>
/// Decides when an accepted/running status.json left by an earlier request may be taken over.
/// </summary>
/// <remarks>
/// A run that dies before writing its final status leaves "running" behind; without this rule
/// every later request is skipped as busy until someone repairs the file by hand.
/// </remarks>
public static class RunStatusStalePolicy
{
    public static readonly TimeSpan AuthLoginStaleTimeout = TimeSpan.FromSeconds(90);

    // Far above a normal push (about 20 s) so a live run is never treated as abandoned.
    public static readonly TimeSpan RunStaleTimeout = TimeSpan.FromMinutes(10);

    public static bool CanTakeOver(
        string requestCommand,
        string? requestIdentity,
        RunStatusSnapshot snapshot,
        DateTimeOffset now)
    {
        var updatedAt = snapshot.ResolveUpdatedAt();
        if (updatedAt == null)
        {
            return false;
        }

        var age = now - updatedAt.Value;

        if (IsAuthLoginRetry(requestCommand, snapshot))
        {
            return age >= AuthLoginStaleTimeout;
        }

        // The same request must never run twice, however old its status is.
        var existingIdentity = snapshot.ResolvePublicRequestIdentity();
        if (string.IsNullOrWhiteSpace(requestIdentity)
            || string.Equals(existingIdentity, requestIdentity, StringComparison.Ordinal))
        {
            return false;
        }

        return age >= RunStaleTimeout;
    }

    private static bool IsAuthLoginRetry(string requestCommand, RunStatusSnapshot snapshot)
    {
        return string.Equals(requestCommand, "run/auth/login", StringComparison.OrdinalIgnoreCase)
            && string.Equals(snapshot.Command, "auth-login", StringComparison.OrdinalIgnoreCase);
    }
}
