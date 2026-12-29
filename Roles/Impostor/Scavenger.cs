using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] スカベンジャー。キルした死体は通報できない(ホストだけでは消せないので見た目は残る)。
/// TownOfHost_L(元は TOH-Y)の仕様を参考に作り直した。
/// </summary>
public sealed class Scavenger : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Scavenger),
            player => new Scavenger(player),
            CustomRoles.Scavenger,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            45000,
            SetupOptionItem,
            "scv"
        );
    public Scavenger(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        // ベイトは通報されるのが能力なので、そのままにする
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide || info.AttemptTarget.Is(CustomRoles.Bait)) return;
        Cleaner.MarkUnreportable(info.AttemptTarget.PlayerId);
    }
}
