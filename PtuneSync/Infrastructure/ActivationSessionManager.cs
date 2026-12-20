using System;
using System.Collections.Generic;
using PtuneSync.Infrastructure;

public static class SessionNames
{
    public const string RunAuthLogin = "run-auth-login";
    public const string RunAuthStatus = "run-auth-status";
    public const string RunDiff = "run-diff";
    public const string RunLaunch = "run-launch";
    public const string RunPing = "run-ping";
    public const string RunPull = "run-pull";
    public const string RunPush = "run-push";
    public const string RunReview = "run-review";
}

public static class ActivationSessionManager
{
    private static readonly HashSet<string> _pendingOps = new();

    /// <summary>
    /// GUIモードでは Session End しても Exit しない
    /// 初期値: false → プロトコル起動の場合のみ Exit
    /// </summary>
    public static bool IsGuiMode { get; set; } = false;

    public static void Begin(string op)
    {
        _pendingOps.Add(op);
        AppLog.Debug("[Session] Begin {0}", op);
    }

    public static void End(string op)
    {
        _pendingOps.Remove(op);
        AppLog.Debug("[Session] End {0}", op);

        TryShutdownIfIdle();
    }

    public static void TryShutdownIfIdle()
    {
        if (_pendingOps.Count != 0)
        {
            AppLog.Debug("[Session] Pending operations remain: {0}", _pendingOps.Count);
            return;
        }

        if (IsGuiMode)
        {
            AppLog.Info("[Session] Completed (GUI mode) → stay alive");
            return;
        }

        AppLog.Info("[Session] All operations complete → Exit");
        Environment.Exit(0);
    }
}
