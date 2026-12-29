using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 追跡者。キルボタンで印を付けた相手は、次のキルが 1 回空振りする。最後まで生き残ると追加勝利。
/// EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Pursuer : RoleBase, IKiller, IAdditionalWinner, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pursuer),
            player => new Pursuer(player),
            CustomRoles.Pursuer,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            53400,
            SetupOptionItem,
            "prs",
            "#c9a227",
            true
        );
    public Pursuer(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { PursuerUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.PursuerUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private readonly HashSet<byte> marks = new();

    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive() && remaining > 0;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (remaining <= 0 || !marks.Add(target.PlayerId)) return;
        remaining--;
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>印の付いた人のキルなら空振りにして true(ホストだけ)</summary>
    public static bool TryMisfire(PlayerControl killer)
    {
        foreach (var pc in Main.AllAlivePlayerControls)
            if (pc.GetRoleClass() is Pursuer pursuer && pursuer.marks.Remove(killer.PlayerId))
                return true;
        return false;
    }
    public bool CheckWin(ref CustomRoles winnerRole) => Player.IsAlive();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && marks.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "✖") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
