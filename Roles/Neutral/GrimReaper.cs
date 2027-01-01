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
/// [TOH-KR] 死神。キルボタンで印を付ける。印が消える前に会議が開くと相手は死ぬ。最後の殺し手になると勝利。死体は通報できない。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class GrimReaper : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(GrimReaper),
            player => new GrimReaper(player),
            CustomRoles.GrimReaper,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            76000,
            SetupOptionItem,
            "grm",
            "#4b0082", true, countType: CountTypes.GrimReaper, assignInfo: new RoleAssignInfo(CustomRoles.GrimReaper, CustomRoleTypes.Neutral) { AssignCountRule = new(1, 1, 1) }
        );
    public GrimReaper(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem ActiveTime;
    private static OptionItem CanVent;
    private enum OptionName { GrimReaperActiveTime }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ActiveTime = FloatOptionItem.Create(RoleInfo, 11, OptionName.GrimReaperActiveTime, new(5f, 180f, 5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.CanVent, true, false);
    }

    private byte markedId = byte.MaxValue;
    private float left;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(markedId);
    }
    public override void ReceiveRPC(MessageReader reader) => markedId = reader.ReadByte();

    public bool CanUseKillButton() => Player.IsAlive() && markedId == byte.MaxValue;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (markedId != byte.MaxValue) return;
        markedId = target.PlayerId;
        left = ActiveTime.GetFloat();
        SendRPC();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    private void Clear()
    {
        markedId = byte.MaxValue;
        SendRPC();
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || markedId == byte.MaxValue) return;
        left -= Time.fixedDeltaTime;
        if (left > 0f) return;
        Clear();
        Player.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost || markedId == byte.MaxValue) return;
        var marked = Utils.GetPlayerById(markedId);
        Clear();
        if (!Player.IsAlive() || marked == null || !marked.IsAlive()) return;
        // 通報した人がここで死ぬと会議が開かなくなるので、その時は会議の後に死なせる
        if (marked.PlayerId != reporter.PlayerId) SnrTools.Kill(Player, marked, CustomDeathReason.Spell);
        else if (!SnrTools.IsProtected(Player, marked))
            MeetingHudPatch.TryAddAfterMeetingDeathPlayers(CustomDeathReason.Spell, marked.PlayerId);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && seen.PlayerId == markedId ? Utils.ColorString(RoleInfo.RoleColor, "◆") : "";
    }
}
