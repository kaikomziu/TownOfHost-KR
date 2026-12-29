using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] ナイス猫又。追放されると、生きている人を1人ランダムで道連れにする。SuperNewRoles の NiceNekomata から</summary>
public sealed class NiceNekomata : RoleBase, INekomata
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(NiceNekomata),
            player => new NiceNekomata(player),
            CustomRoles.NiceNekomata,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            43000,
            null,
            "nnk",
            "#ffffff"
        );
    public NiceNekomata(PlayerControl player) : base(RoleInfo, player) { }

    // Revenge も含めるのは、道連れにされた猫又が続けて道連れにできるように(SNR と同じ)
    public bool DoRevenge(CustomDeathReason deathReason) => deathReason is CustomDeathReason.Vote or CustomDeathReason.Revenge;
    public bool IsCandidate(PlayerControl player) => true;
}
