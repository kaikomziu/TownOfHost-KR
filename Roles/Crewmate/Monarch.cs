using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] モナーク。キルボタンで相手を騎士にして、追加の票を与える。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Monarch : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Monarch),
            player => new Monarch(player),
            CustomRoles.Monarch,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            46100,
            SetupOptionItem,
            "mnc",
            "#c77dff",
            true
        );
    public Monarch(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private static OptionItem ExtraVotes;
    private enum OptionName { MonarchUses, MonarchExtraVotes }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 60f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.MonarchUses, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        ExtraVotes = IntegerOptionItem.Create(RoleInfo, 12, OptionName.MonarchExtraVotes, new(1, 5, 1), 1, false)
            .SetValueFormat(OptionFormat.Votes);
    }

    private int remaining;
    private readonly HashSet<byte> knights = new();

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
        sender.Writer.Write(string.Join(",", knights));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        knights.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) knights.Add(id);
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        // もともと追加の票がある村長は騎士にできない
        if (remaining <= 0 || target.Is(CustomRoles.Mayor) || !knights.Add(target.PlayerId)) return;
        remaining--;
        SendRPC();
        Logger.Info($"{killer.GetNameWithRole()} が {target.GetNameWithRole()} を騎士にした", "Monarch");
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        var (votedForId, numVotes, doVote) = base.ModifyVote(voterId, sourceVotedForId, isIntentional);
        if (knights.Contains(voterId)) numVotes = 1 + ExtraVotes.GetInt();
        return (votedForId, numVotes, doVote);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && knights.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "♛") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
