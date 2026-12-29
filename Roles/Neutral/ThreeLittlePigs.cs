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

/// <summary>[TOH-KR] 三匹の子豚。3 人 1 組。全員生き残るか、ほかの殺人者がいなくなって誰かが生き残ると勝利を横取りする。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class ThreeLittlePigs : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ThreeLittlePigs),
            player => new ThreeLittlePigs(player),
            CustomRoles.ThreeLittlePigs,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            66600,
            null,
            "tlpg",
            "#f7a8b8",
            assignInfo: new RoleAssignInfo(CustomRoles.ThreeLittlePigs, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(3, 3, 3)
            }
        );
    public ThreeLittlePigs(PlayerControl player) : base(RoleInfo, player)
    { }

    /// <summary>勝利を横取りできるか</summary>
    public static bool CanSteal()
    {
        var alive = Main.AllAlivePlayerControls.Count(p => p.Is(CustomRoles.ThreeLittlePigs));
        if (alive >= 3) return true;
        return alive > 0 && !Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoleTypes.Impostor)
            || (p.Is(CustomRoleTypes.Neutral) && p.GetRoleClass() is IKiller { IsKiller: true }));
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && seen.Is(CustomRoles.ThreeLittlePigs) ? Utils.ColorString(RoleInfo.RoleColor, "♣") : "";
    }
}
