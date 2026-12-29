using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] マーベリック。自由にキルできる。最後まで生き残ると追加勝利。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Maverick : RoleBase, IKiller, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Maverick),
            player => new Maverick(player),
            CustomRoles.Maverick,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            63700,
            SetupOptionItem,
            "mav27",
            "#781717",
            true
        );
    public Maverick(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem KillCooldown;
    private static OptionItem CanVent;
    private static OptionItem ImpostorVision;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, true, false);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.ImpostorVision, true, false);
    }

    public bool CanUseKillButton() => Player.IsAlive();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public bool CheckWin(ref CustomRoles winnerRole) => Player.IsAlive();
}
