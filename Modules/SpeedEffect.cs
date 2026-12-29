using System.Collections.Generic;
using UnityEngine;
using TownOfHost.Attributes;

namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] 一時的な加速と停止をまとめて管理する。役職ごとに「今の速さを覚えて後で戻す」と、
/// 効果が重なった時に速いまま(遅いまま)残るので、元の速さは 1 人につき 1 つだけ覚える。
/// </summary>
public static class SpeedEffect
{
    private sealed class State
    {
        public float Base;
        public readonly Dictionary<int, float> Effects = new();
    }
    private static readonly Dictionary<byte, State> states = new();
    private static int lastId;

    [GameModuleInitializer]
    public static void Init() => states.Clear();

    /// <summary>効果を足して番号を返す。倍率 0 は停止</summary>
    public static int Add(PlayerControl player, float multiplier)
    {
        if (!states.TryGetValue(player.PlayerId, out var state))
            states[player.PlayerId] = state = new State { Base = Main.AllPlayerSpeed[player.PlayerId] };
        state.Effects[++lastId] = multiplier;
        Apply(player, state);
        return lastId;
    }
    public static void Remove(PlayerControl player, int id)
    {
        if (player == null || !states.TryGetValue(player.PlayerId, out var state) || !state.Effects.Remove(id)) return;
        Apply(player, state);
        if (state.Effects.Count == 0) states.Remove(player.PlayerId);
    }
    /// <summary>決まった秒数だけ効果をかける</summary>
    public static void AddFor(PlayerControl player, float multiplier, float seconds)
    {
        var id = Add(player, multiplier);
        _ = new LateTask(() => Remove(player, id), seconds, "SpeedEffect");
    }
    /// <summary>元の速さそのものを下げる(ゾンビ)</summary>
    public static void Slow(PlayerControl player, float amount)
    {
        if (states.TryGetValue(player.PlayerId, out var state))
        {
            state.Base = Mathf.Max(0.3f, state.Base - amount);
            Apply(player, state);
            return;
        }
        Main.AllPlayerSpeed[player.PlayerId] = Mathf.Max(0.3f, Main.AllPlayerSpeed[player.PlayerId] - amount);
        player.MarkDirtySettings();
    }
    private static void Apply(PlayerControl player, State state)
    {
        var speed = state.Base;
        var stopped = false;
        foreach (var multiplier in state.Effects.Values)
        {
            if (multiplier <= 0f) stopped = true;
            else speed *= multiplier;
        }
        Main.AllPlayerSpeed[player.PlayerId] = stopped ? Main.MinSpeed : speed;
        player.MarkDirtySettings();
    }
}
