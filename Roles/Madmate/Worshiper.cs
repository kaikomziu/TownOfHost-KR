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

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] 崇拝者。ベントを使うと自殺できるマッドメイト。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Worshiper : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Worshiper),
            player => new Worshiper(player),
            CustomRoles.Worshiper,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Madmate,
            66300,
            null,
            "wsp",
            introSound: () => GetIntroSound(RoleTypes.Impostor)
        );
    public Worshiper(PlayerControl player) : base(RoleInfo, player)
    { }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = 15f;
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return false;
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !Player.IsAlive()) return;
            PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
            Player.RpcMurderPlayer(Player);
        }, 0.5f, "Worshiper");
        return false;
    }
}
