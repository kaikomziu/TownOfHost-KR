using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 狼憑き。クルーだが、占うと人狼に見える。</summary>
public sealed class Wolfish : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Wolfish),
            player => new Wolfish(player),
            CustomRoles.Wolfish,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            64700,
            null,
            "wfs",
            "#b0765a"
        );
    public Wolfish(PlayerControl player) : base(RoleInfo, player)
    { }
}
