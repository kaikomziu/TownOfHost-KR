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

/// <summary>[TOH-KR] 陰陽師。殺す力を持つ人がわかる。最後まで生き残ると勝利を横取りする。生存人数には数えない。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class OrientalShaman : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(OrientalShaman),
            player => new OrientalShaman(player),
            CustomRoles.OrientalShaman,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            66900,
            null,
            "osm",
            "#7d6bd1",
            countType: CountTypes.None
        );
    public OrientalShaman(PlayerControl player) : base(RoleInfo, player)
    { }

    public bool CanSteal() => Player.IsAlive();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && (seen.Is(CustomRoleTypes.Impostor) || seen.GetRoleClass() is IKiller { IsKiller: true }) ? Utils.ColorString(RoleInfo.RoleColor, "☯") : "";
    }
}
