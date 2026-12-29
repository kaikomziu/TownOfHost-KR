using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ブラッドナイト。キルすると少しの間キルされない。最後の殺人者になると勝利。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class BloodKnight : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(BloodKnight),
            player => new BloodKnight(player),
            CustomRoles.BloodKnight,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            63800,
            SetupOptionItem,
            "blo28",
            "#630000",
            true,
            countType: CountTypes.BloodKnight
        );
    public BloodKnight(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem KillCooldown;
    private static OptionItem CanVent;
    private static OptionItem ImpostorVision;
    private static OptionItem Duration;
    private enum OptionName { BloodKnightShield }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, true, false);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.ImpostorVision, true, false);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.BloodKnightShield, new(2.5f, 30f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public bool CanUseKillButton() => Player.IsAlive();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());
    private float until;
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!info.IsSuicide) until = Time.time + Duration.GetFloat();
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || !(Time.time < until)) return true;
        info.CanKill = false;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }

}
