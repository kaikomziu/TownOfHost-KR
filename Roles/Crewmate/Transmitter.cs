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
/// [TOH-KR] トランスミッター。タスクを終えると、一番近い人の場所へ移動する。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Transmitter : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Transmitter),
            player => new Transmitter(player),
            CustomRoles.Transmitter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61200,
            null,
            "tra2",
            "#90be6d"
        );
    public Transmitter(PlayerControl player) : base(RoleInfo, player)
    { }
    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        var near = Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && !p.inVent)
            .OrderBy(p => Vector2.Distance(p.transform.position, Player.transform.position)).FirstOrDefault();
        if (near != null && RoleTools.CanMove(Player))
        {
            Vector2 to = near.transform.position;
            _ = new LateTask(() => Player.RpcSnapToForced(to), 0.5f, "Transmitter");
        }
        return true;
    }

}
