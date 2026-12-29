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

/// <summary>[TOH-KR] 賢者。ベントで聖なる盾を張り、動けない代わりに襲った人を返り討ちにする。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class WiseMan : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(WiseMan),
            player => new WiseMan(player),
            CustomRoles.WiseMan,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            65300,
            SetupOptionItem,
            "wsm",
            "#ffe27a"
        );
    public WiseMan(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private enum OptionName { WiseManDuration }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.WiseManDuration, new(2.5f, 30f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float until;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost) return false;
        until = Time.time + Duration.GetFloat();
        SpeedEffect.AddFor(Player, 0f, Duration.GetFloat());
        return false;
    }
    public override void OnStartMeeting() => until = 0f;
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || Time.time >= until) return true;
        info.CanKill = false;
        var killer = info.AttemptKiller;
        PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Kill;
        killer.SetRealKiller(Player);
        killer.RpcMurderPlayer(killer);
        return false;
    }
}
