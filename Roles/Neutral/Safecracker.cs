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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 金庫破り。タスクを全部終えた時点で単独勝利する。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Safecracker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Safecracker),
            player => new Safecracker(player),
            CustomRoles.Safecracker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            67000,
            null,
            "sfc",
            "#c9a227"
        );
    public Safecracker(PlayerControl player) : base(RoleInfo, player, () => HasTask.ForRecompute)
    { }

    public override bool OnCompleteTask()
    {
        if (AmongUsClient.Instance.AmHost && IsTaskFinished && Player.IsAlive() && CustomWinnerHolder.WinnerTeam == CustomWinner.Default)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Safecracker);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }
        return true;
    }
}
