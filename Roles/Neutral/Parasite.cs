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
/// [TOH-KR] 寄生者。キルボタンで 1 人に取り憑く。試合の終わりに、取り憑いた相手が勝つ側で、相手も自分も生きていれば、勝利を乗っ取る。
/// </summary>
public sealed class Parasite : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Parasite),
            player => new Parasite(player),
            CustomRoles.Parasite,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            73700,
            SetupOptionItem,
            "prt",
            "#9b5de5",
            true
        );
    public Parasite(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte hostId = byte.MaxValue;
    /// <summary>取り憑いている相手(死んでいたら null)</summary>
    private PlayerControl Victim
    {
        get
        {
            var target = hostId == byte.MaxValue ? null : Utils.GetPlayerById(hostId);
            return target != null && target.IsAlive() ? target : null;
        }
    }
    public bool IsKiller => false;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public bool CanUseKillButton() => Player.IsAlive() && Victim == null;
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (Victim != null) return;
        hostId = target.PlayerId;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>乗っ取れる状態か(勝者が決まった直後、ほかの乗っ取りより前に調べる)</summary>
    public bool CanSteal()
    {
        var victim = Victim;
        return Player.IsAlive() && victim != null
            && (CustomWinnerHolder.WinnerIds.Contains(victim.PlayerId) || CustomWinnerHolder.WinnerRoles.Contains(victim.GetCustomRole()));
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(hostId);
    }
    public override void ReceiveRPC(MessageReader reader) => hostId = reader.ReadByte();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == hostId ? Utils.ColorString(RoleInfo.RoleColor, "♣") : "";
    }
}
