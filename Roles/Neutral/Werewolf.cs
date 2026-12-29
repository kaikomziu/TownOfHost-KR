using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 人狼。ベントを押すと少しの間キルクールが短くなる。最後の殺人者になると勝利。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Werewolf : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Werewolf),
            player => new Werewolf(player),
            CustomRoles.Werewolf,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            63900,
            SetupOptionItem,
            "wer29",
            "#964b00",
            true,
            countType: CountTypes.Werewolf
        );
    public Werewolf(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem KillCooldown;
    private static OptionItem CanVent;
    private static OptionItem ImpostorVision;
    private static OptionItem Duration;
    private static OptionItem Rampage;
    private enum OptionName { WerewolfDuration, WerewolfCooldown }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, true, false);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.ImpostorVision, true, false);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.WerewolfDuration, new(5f, 30f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Rampage = FloatOptionItem.Create(RoleInfo, 12, OptionName.WerewolfCooldown, new(2.5f, 15f, 2.5f), 2.5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public bool CanUseKillButton() => Player.IsAlive();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());
    private bool rampage;
    private float readyAt;
    public float CalculateKillCooldown() => rampage ? Rampage.GetFloat() : KillCooldown.GetFloat();
    private void Refresh()
    {
        Player.ResetKillCooldown();
        Player.SyncSettings();
        _ = new LateTask(() => Player.SetKillCooldown(), 0.2f, "Werewolf");
    }
    private void Stop()
    {
        if (!rampage) return;
        rampage = false;
        Refresh();
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (!AmongUsClient.Instance.AmHost) return false;
        if (!rampage && Time.time >= readyAt && Player.IsAlive())
        {
            rampage = true;
            readyAt = Time.time + Duration.GetFloat() + 30f;
            Refresh();
            _ = new LateTask(Stop, Duration.GetFloat(), "WerewolfStop");
        }
        return false;
    }
    public override void OnStartMeeting() => rampage = false;
}
