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
/// [TOH-KR] 海賊。最初に倒したクルーが一味になる。一味がタスクを進めるほど、海賊ができることが増える。最後の殺し手になると、一味と一緒に勝利。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Pirate : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pirate),
            player => new Pirate(player),
            CustomRoles.Pirate,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            76200,
            SetupOptionItem,
            "pir",
            "#cc4b33", true, countType: CountTypes.Pirate, assignInfo: new RoleAssignInfo(CustomRoles.Pirate, CustomRoleTypes.Neutral) { AssignCountRule = new(1, 1, 1) }
        );
    public Pirate(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Limit;
    private static OptionItem ImpostorVision;
    private enum OptionName { PirateLimit }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Limit = IntegerOptionItem.Create(RoleInfo, 11, OptionName.PirateLimit, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.ImpostorVision, true, false);
    }

    /// <summary>一味にした人。いなければ byte.MaxValue</summary>
    public byte GangId { get; private set; } = byte.MaxValue;
    private int meetings;
    private int rate;
    private bool spotted;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(GangId);
        sender.Writer.Write(rate);
    }
    public override void ReceiveRPC(MessageReader reader) => (GangId, rate) = (reader.ReadByte(), reader.ReadInt32());

    public bool CanUseKillButton() => Player.IsAlive() && (GangId == byte.MaxValue || rate >= 50);
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => GangId != byte.MaxValue && rate >= 25;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide || GangId != byte.MaxValue) return;
        // 一味にできるのはクルーだけ(タスクを持っている必要がある)
        if (info.AttemptTarget.Is(CustomRoleTypes.Crewmate)) return;
        info.DoKill = false;
        info.AttemptKiller.SetKillCooldown();
    }
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide || GangId != byte.MaxValue) return;
        GangId = info.AttemptTarget.PlayerId;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GangId == byte.MaxValue) return;
        var task = PlayerState.GetByPlayerId(GangId).GetTaskState();
        var next = task.hasTasks && task.AllTasksCount > 0 ? task.CompletedTasksCount * 100 / task.AllTasksCount : 0;
        if (next == rate) return;
        rate = next;
        SendRPC();
        if (rate >= 100 && !spotted)
        {
            spotted = true;
            foreach (var pc in Main.AllPlayerControls)
                if (pc.Is(CustomRoleTypes.Impostor)) NameColorManager.Add(Player.PlayerId, pc.PlayerId);
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || GangId != byte.MaxValue) return;
        if (++meetings >= Limit.GetInt())
            MeetingHudPatch.TryAddAfterMeetingDeathPlayers(CustomDeathReason.Suicide, Player.PlayerId);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == GangId ? Utils.ColorString(RoleInfo.RoleColor, "▲") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, GangId == byte.MaxValue ? $"({meetings}/{Limit.GetInt()})" : $"({rate}%)");
}
