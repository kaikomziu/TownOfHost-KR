using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] 大狼。占っても人間に見えるインポスター。</summary>
public sealed class AlphaWolf : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(AlphaWolf),
            player => new AlphaWolf(player),
            CustomRoles.AlphaWolf,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            64800,
            null,
            "apw"
        );
    public AlphaWolf(PlayerControl player) : base(RoleInfo, player)
    { }
}
