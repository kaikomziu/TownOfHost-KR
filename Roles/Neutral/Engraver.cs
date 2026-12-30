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
/// [TOH-KR] 刻印者。キルボタンで印を付ける。試合の終わりに生きていて、ほかの生存者全員に印が付いていれば、勝利を乗っ取る。
/// </summary>
public sealed class Engraver : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Engraver),
            player => new Engraver(player),
            CustomRoles.Engraver,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            73800,
            SetupOptionItem,
            "egv",
            "#d4a373",
            true
        );
    public Engraver(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<byte> marks = new();
    public bool IsKiller => false;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public bool CanUseKillButton() => Player.IsAlive();
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (!marks.Add(target.PlayerId)) return;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    private int Left() => Main.AllAlivePlayerControls.Count(p => p.PlayerId != Player.PlayerId && !marks.Contains(p.PlayerId));
    public bool CanSteal() => Player.IsAlive() && Left() == 0;
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write((byte)marks.Count);
        foreach (var id in marks) sender.Writer.Write(id);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        marks.Clear();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++) marks.Add(reader.ReadByte());
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && marks.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "✚") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"(残り{Left()})");
}
