using System;
using System.Collections.Generic;
using TownOfHost.Attributes;

namespace TownOfHost.Modules;

/// <summary>[TOH-KR] 倒された時刻を覚えておく(警察医・遺言伝達者が使う)</summary>
public static class DeathClock
{
    private static readonly Dictionary<byte, DateTime> times = new();

    [GameModuleInitializer]
    public static void Init() => times.Clear();
    public static void Record(byte playerId) => times[playerId] = DateTime.UtcNow;
    public static bool TryGetSecondsAgo(byte playerId, out float seconds)
    {
        var found = times.TryGetValue(playerId, out var time);
        seconds = found ? (float)(DateTime.UtcNow - time).TotalSeconds : 0f;
        return found;
    }
}
