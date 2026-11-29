using System;
using System.Collections;
using System.Reflection;
using TaleWorlds.Core;

namespace ChronicleFramework;

// GameStateManager.OnTick sends OnIdleTick instead of OnTick while any active-state disable request
// lives, which stops Campaign.RealTick without touching a single campaign flag. The usual holders are
// GauntletSceneNotification and GauntletQueryManager, so report the type instead of guessing from
// "the campaign clock is frozen".
internal static class ChronicleGameStateIdleGate
{
    internal static string? HolderTypeName(GameStateManager? manager)
    {
        if (manager is null) return null;
        var field = typeof(GameStateManager).GetField("_activeStateDisableRequests", BindingFlags.Instance | BindingFlags.NonPublic);
        if (field?.GetValue(manager) is not IEnumerable requests) return null;
        foreach (var request in requests)
        {
            if ((request as WeakReference)?.Target is { } target) return target.GetType().FullName;
        }
        return null;
    }
}
