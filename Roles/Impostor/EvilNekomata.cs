using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] イビル猫又。追放されると、生きている人を1人ランダムで道連れにする。SuperNewRoles の EvilNekomata から</summary>
public sealed class EvilNekomata : RoleBase, IImpostor, INekomata
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilNekomata),
            player => new EvilNekomata(player),
            CustomRoles.EvilNekomata,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            43100,
            SetupOptionItem,
            "enk"
        );
    public EvilNekomata(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem ExcludeImpostor;
    private enum OptionName { EvilNekomataExcludeImpostor }
    private static void SetupOptionItem()
        => ExcludeImpostor = BooleanOptionItem.Create(RoleInfo, 10, OptionName.EvilNekomataExcludeImpostor, false, false);

    public bool DoRevenge(CustomDeathReason deathReason) => deathReason is CustomDeathReason.Vote or CustomDeathReason.Revenge;
    public bool IsCandidate(PlayerControl player)
        => !ExcludeImpostor.GetBool() || !player.Is(CustomRoleTypes.Impostor);
}
