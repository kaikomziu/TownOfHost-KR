using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] キリングマシン。キルクールがとても短いが、通報・会議・ベント・サボタージュができない。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class KillingMachine : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(KillingMachine),
            player => new KillingMachine(player),
            CustomRoles.KillingMachine,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            63300,
            SetupOptionItem,
            "kil23"
        );
    public KillingMachine(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public bool CanUseSabotageButton() => false;
    public bool CanUseImpostorVentButton() => false;
}
