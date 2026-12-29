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

/// <summary>[TOH-KR] スクイッド。ベントで警戒状態になり、襲われても防いで逃げ足が速くなる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Squid : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Squid),
            player => new Squid(player),
            CustomRoles.Squid,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            65100,
            SetupOptionItem,
            "sqd",
            "#e06a6a"
        );
    public Squid(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private enum OptionName { SquidDuration }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.SquidDuration, new(2.5f, 60f, 2.5f), 10f, false)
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
        if (AmongUsClient.Instance.AmHost) until = Time.time + Duration.GetFloat();
        return false;
    }
    public override void OnStartMeeting() => until = 0f;
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || Time.time >= until) return true;
        until = 0f;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        info.AttemptKiller.KillFlash();
        SpeedEffect.AddFor(Player, 1.5f, 5f);
        return false;
    }
}
