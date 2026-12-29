using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 副官。キルボタンで、相手のキルクールを最初からにする。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Deputy : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Deputy),
            player => new Deputy(player),
            CustomRoles.Deputy,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            62400,
            SetupOptionItem,
            "dep14",
            "#e9c46a",
            true
        );
    public Deputy(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = DeputyUses.GetInt(); }
    private static OptionItem Cooldown;
    private static OptionItem DeputyUses;
    private enum OptionName { DeputyUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 60f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        DeputyUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.DeputyUses, new(1, 15, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && remaining > 0;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        info.DoKill = false;
        if (remaining <= 0) return;
        remaining--;
        var target = info.AttemptTarget;
        if (target.Is(CustomRoleTypes.Impostor) || target.GetRoleClass() is IKiller { IsKiller: true }) target.SetKillCooldown();
        info.AttemptKiller.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");

}
