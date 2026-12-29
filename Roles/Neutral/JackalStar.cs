using AmongUs.GameOptions;

using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// ジャッカルスター(Town Of Host-P-P から移植)
/// スター(<see cref="Crewmate.Star"/>)のジャッカル陣営版。能力なし。
/// ゲーム開始時から全員視点で名前が黄色く見え、ジャッカル陣営が勝つと一緒に勝利する。
/// 人数判定ではクルー側として数える(マッドメイトと同じ扱い)。ジャッカルが有効なときだけ配役される。
/// </summary>
public sealed class JackalStar : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(JackalStar),
            player => new JackalStar(player),
            CustomRoles.JackalStar,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            57100,
            null,
            "jast",
            "#ffff00",
            assignInfo: new RoleAssignInfo(CustomRoles.JackalStar, CustomRoleTypes.Neutral)
            {
                // ジャッカルが存在するときだけ排出する
                IsInitiallyAssignableCallBack = () => CustomRoles.Jackal.IsEnable() || CustomRoles.JackalWaveCannon.IsEnable()
            }
        );
    public JackalStar(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    { }

    /// <summary>ジャッカル陣営の勝利時に、ジャッカルスターも勝者に加える(CheckGameEndPatch から呼ぶ)</summary>
    public static void AddWinnersOnJackalWin()
    {
        foreach (var pc in Main.AllPlayerControls)
        {
            if (pc.Is(CustomRoles.JackalStar))
                CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
        }
    }
}
