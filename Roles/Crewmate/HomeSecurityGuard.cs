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

/// <summary>[TOH-KR] 自宅警備員。タスクがないクルー。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class HomeSecurityGuard : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(HomeSecurityGuard),
            player => new HomeSecurityGuard(player),
            CustomRoles.HomeSecurityGuard,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            65500,
            null,
            "hsg",
            "#8a9bb5"
        );
    public HomeSecurityGuard(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
}
