using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 時の番人。ベントで時の盾を張り、襲われると防いでほかの全員の位置を巻き戻す。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class TimeMaster : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TimeMaster),
            player => new TimeMaster(player),
            CustomRoles.TimeMaster,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            67200,
            SetupOptionItem,
            "tms",
            "#4a78d6"
        );
    public TimeMaster(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Rewind;
    private enum OptionName { TimeMasterDuration, TimeMasterRewind }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.TimeMasterDuration, new(2.5f, 20f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Rewind = FloatOptionItem.Create(RoleInfo, 12, OptionName.TimeMasterRewind, new(1f, 10f, 1f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float until;
    private float sample;
    private readonly List<Dictionary<byte, Vector2>> history = new();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (AmongUsClient.Instance.AmHost) until = Time.time + Duration.GetFloat();
        return false;
    }
    public override void OnStartMeeting() { until = 0f; history.Clear(); }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !player.IsAlive()) return;
        sample -= Time.fixedDeltaTime;
        if (sample > 0f) return;
        sample = 0.5f;
        history.Add(Main.AllAlivePlayerControls.Where(RoleTools.CanMove).ToDictionary(p => p.PlayerId, p => (Vector2)p.transform.position));
        while (history.Count > (int)(Rewind.GetFloat() * 2f) + 1) history.RemoveAt(0);
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || Time.time >= until) return true;
        until = 0f;
        info.CanKill = false;
        if (history.Count > 0)
            foreach (var pair in history[0])
            {
                var pc = Utils.GetPlayerById(pair.Key);
                if (pc == null || pc.PlayerId == Player.PlayerId || !RoleTools.CanMove(pc) || Roles.Neutral.Pelican.IsSwallowed(pc.PlayerId)) continue;
                pc.RpcSnapToForced(pair.Value);
            }
        info.AttemptKiller.KillFlash();
        return false;
    }
}
