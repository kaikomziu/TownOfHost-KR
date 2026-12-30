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
/// [TOH-KR] サバイバー。最後まで生き残ると、勝った陣営と一緒に勝つ。ペットを撫でると、しばらくキルを防ぐ。
/// </summary>
public sealed class Survivor : PetAbilityRole, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Survivor),
            player => new Survivor(player),
            CustomRoles.Survivor,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            73600,
            SetupOptionItem,
            "svv",
            "#e8d96a"
        );
    public Survivor(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private static OptionItem Uses;
    private enum OptionName { SurvivorDuration, SurvivorUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.SurvivorDuration, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 12, OptionName.SurvivorUses, new(1, 15, 1), 4, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private float shieldUntil;
    public bool Shielded => Player.IsAlive() && Time.time < shieldUntil;

    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool CanUsePet => remaining > 0;
    protected override bool UseAbility()
    {
        remaining--;
        using (var sender = CreateSender()) sender.Writer.Write(remaining);
        shieldUntil = Time.time + Duration.GetFloat();
        _ = new LateTask(() => { if (!GameStates.IsMeeting) Utils.NotifyRoles(SpecifySeer: Player); }, Duration.GetFloat() + 0.2f, "SurvivorEnd");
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
    public static bool IsShielded(PlayerControl target) => target.GetRoleClass() is Survivor survivor && survivor.Shielded;
    public bool CheckWin(ref CustomRoles winnerRole) => Player.IsAlive();
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && Shielded ? Utils.ColorString(RoleInfo.RoleColor, "◎") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
