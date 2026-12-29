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

/// <summary>[TOH-KR] スパイ。インポスターには、仲間のインポスターのように赤く見える。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Spy : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Spy),
            player => new Spy(player),
            CustomRoles.Spy,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            67700,
            null,
            "spy",
            "#e0604c"
        );
    public Spy(PlayerControl player) : base(RoleInfo, player)
    { }
}
