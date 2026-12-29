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
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] ジャッカルフレンズ。ジャッカル側の狂人で、ジャッカルが勝てば一緒に勝つ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class JackalFriends : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(JackalFriends),
            player => new JackalFriends(player),
            CustomRoles.JackalFriends,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            71400,
            null,
            "jkf",
            "#00b4eb"
        );
    public JackalFriends(PlayerControl player) : base(RoleInfo, player)
    { }
}
