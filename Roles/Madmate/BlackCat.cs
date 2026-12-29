using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] 黒猫。追放されると、インポスター陣営ではない 1 人を道連れにするマッドメイト。</summary>
public sealed class BlackCat : RoleBase, INekomata
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(BlackCat),
            player => new BlackCat(player),
            CustomRoles.BlackCat,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Madmate,
            65000,
            null,
            "bct",
            introSound: () => GetIntroSound(RoleTypes.Impostor)
        );
    public BlackCat(PlayerControl player) : base(RoleInfo, player)
    { }

    public bool DoRevenge(CustomDeathReason deathReason) => deathReason is CustomDeathReason.Vote or CustomDeathReason.Revenge;
    public bool IsCandidate(PlayerControl player) => !player.GetCustomRole().IsImpostorTeam();
}
