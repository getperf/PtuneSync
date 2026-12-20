using System;
using PtuneSync.Protocol;

namespace PtuneSync.Tests.Protocol;

public class RunStatusStalePolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);

    private static RunStatusSnapshot Running(string command, string nonce, TimeSpan age, string phase = "running")
    {
        return new RunStatusSnapshot
        {
            RequestNonce = nonce,
            Command = command,
            Phase = phase,
            Status = "running",
            UpdatedAt = (Now - age).ToString("O"),
        };
    }

    [Fact]
    public void OtherRequest_OlderThanTimeout_CanTakeOver()
    {
        var snapshot = Running("pull", "old-nonce", TimeSpan.FromMinutes(10));

        Assert.True(RunStatusStalePolicy.CanTakeOver("run/diff", "new-nonce", snapshot, Now));
    }

    [Fact]
    public void OtherRequest_AcceptedPhase_OlderThanTimeout_CanTakeOver()
    {
        var snapshot = Running("push", "old-nonce", TimeSpan.FromHours(4), phase: "accepted");

        Assert.True(RunStatusStalePolicy.CanTakeOver("run/push", "new-nonce", snapshot, Now));
    }

    [Fact]
    public void OtherRequest_YoungerThanTimeout_StaysBusy()
    {
        var snapshot = Running("push", "old-nonce", TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));

        Assert.False(RunStatusStalePolicy.CanTakeOver("run/diff", "new-nonce", snapshot, Now));
    }

    [Fact]
    public void SameRequest_NeverTakesOver_EvenWhenOld()
    {
        var snapshot = Running("push", "same-nonce", TimeSpan.FromHours(4));

        Assert.False(RunStatusStalePolicy.CanTakeOver("run/push", "same-nonce", snapshot, Now));
    }

    [Fact]
    public void MissingRequestIdentity_StaysBusy()
    {
        var snapshot = Running("pull", "old-nonce", TimeSpan.FromHours(4));

        Assert.False(RunStatusStalePolicy.CanTakeOver("run/diff", null, snapshot, Now));
    }

    [Fact]
    public void MissingUpdatedAt_StaysBusy()
    {
        var snapshot = Running("pull", "old-nonce", TimeSpan.FromHours(4));
        snapshot.UpdatedAt = "";
        snapshot.Timestamp = "";

        Assert.False(RunStatusStalePolicy.CanTakeOver("run/diff", "new-nonce", snapshot, Now));
    }

    [Fact]
    public void UpdatedAtMissing_FallsBackToTimestamp()
    {
        var snapshot = Running("pull", "old-nonce", TimeSpan.Zero);
        snapshot.UpdatedAt = "";
        snapshot.Timestamp = (Now - TimeSpan.FromMinutes(30)).ToString("O");

        Assert.True(RunStatusStalePolicy.CanTakeOver("run/diff", "new-nonce", snapshot, Now));
    }

    [Fact]
    public void AuthLogin_RetriesAfter90Seconds_EvenForSameRequest()
    {
        var snapshot = Running("auth-login", "same-nonce", TimeSpan.FromSeconds(90));

        Assert.True(RunStatusStalePolicy.CanTakeOver("run/auth/login", "same-nonce", snapshot, Now));
    }

    [Fact]
    public void AuthLogin_StaysBusyBefore90Seconds()
    {
        var snapshot = Running("auth-login", "old-nonce", TimeSpan.FromSeconds(89));

        Assert.False(RunStatusStalePolicy.CanTakeOver("run/auth/login", "new-nonce", snapshot, Now));
    }
}
