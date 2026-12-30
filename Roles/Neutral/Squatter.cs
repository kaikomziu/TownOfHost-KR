using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 居座り屋。会議を決まった回数以上生き延びて、試合の終わりに生きていれば、勝利を乗っ取る。ペットを撫でると、数秒間キルを防ぐ。
/// </summary>
public sealed class Squatter : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Squatter),
            player => new Squatter(player),
            CustomRoles.Squatter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            74100,
            SetupOptionItem,
            "sqt",
            "#bc6c25"
        );
    public Squatter(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = Uses.GetInt(); }

    private static OptionItem Meetings;
    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Uses;
    private enum OptionName { SquatterMeetings, SquatterDuration, SquatterUses }
    private static void SetupOptionItem()
    {
        Meetings = IntegerOptionItem.Create(RoleInfo, 10, OptionName.SquatterMeetings, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        Cooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 12, OptionName.SquatterDuration, new(2.5f, 60f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 13, OptionName.SquatterUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int survived;
    private int remaining;
    private float shieldUntil;
    private bool Shielded => Player.IsAlive() && Time.time < shieldUntil;

    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool CanUsePet => remaining > 0;
    protected override bool UseAbility()
    {
        remaining--;
        SendRPC();
        shieldUntil = Time.time + Duration.GetFloat();
        _ = new LateTask(() => { if (!GameStates.IsMeeting) Utils.NotifyRoles(SpecifySeer: Player); }, Duration.GetFloat() + 0.2f, "SquatterEnd");
        Utils.NotifyRoles(SpecifySeer: Player);
        return true;
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (!Shielded || info.IsSuicide) return true;
        info.AttemptKiller.SetKillCooldown();
        return false;
    }
    /// <summary>キルボタン以外の能力からも守る</summary>
    public static bool IsShielded(PlayerControl target) => target.GetRoleClass() is Squatter squatter && squatter.Shielded;
    public override void AfterMeetingTasks()
    {
        base.AfterMeetingTasks();
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        survived++;
        SendRPC();
    }
    public bool CanSteal() => Player.IsAlive() && survived >= Meetings.GetInt();
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(survived);
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        survived = reader.ReadInt32();
        remaining = reader.ReadInt32();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && Shielded ? Utils.ColorString(RoleInfo.RoleColor, "◎") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(survived >= Meetings.GetInt() ? RoleInfo.RoleColor : Color.gray, $"({survived}/{Meetings.GetInt()})");
}
