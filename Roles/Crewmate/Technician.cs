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

/// <summary>[TOH-KR] テクニシャン。サボタージュ中だけベントを使える。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Technician : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Technician),
            player => new Technician(player),
            CustomRoles.Technician,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            65200,
            null,
            "tch",
            "#6fb7d6"
        );
    public Technician(PlayerControl player) : base(RoleInfo, player)
    { }

    private int currentVent = -1;

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = 0f;
        AURoleOptions.EngineerInVentMaxTime = 0f;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!RoleTools.IsSabotaged()) return false;
        currentVent = ventId;
        return true;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || currentVent < 0) return;
        if (!player.inVent) { if (!player.walkingToVent) currentVent = -1; return; }
        if (RoleTools.IsSabotaged()) return;
        player.MyPhysics.RpcBootFromVent(currentVent);
        currentVent = -1;
    }
}
