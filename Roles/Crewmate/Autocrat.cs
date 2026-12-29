using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] オートクラット。タスクを終えると、一番近い人を自分の場所へ呼ぶ。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Autocrat : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Autocrat),
            player => new Autocrat(player),
            CustomRoles.Autocrat,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61300,
            null,
            "aut3",
            "#e76f51"
        );
    public Autocrat(PlayerControl player) : base(RoleInfo, player)
    { }
    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        var near = Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && RoleTools.CanMove(p) && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId))
            .OrderBy(p => Vector2.Distance(p.transform.position, Player.transform.position)).FirstOrDefault();
        near?.RpcSnapToForced(Player.transform.position);
        return true;
    }

}
