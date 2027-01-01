using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 白ハッカー。タスクを終えた後、会議で自分に投票してから相手を選ぶと発信器を付けられる。次の会議が終わるまで、相手が最後にいた部屋が分かる。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class WhiteHacker : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(WhiteHacker),
            player => new WhiteHacker(player),
            CustomRoles.WhiteHacker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74600,
            SetupOptionItem,
            "wh",
            "#e8e8e8"
        );
    public WhiteHacker(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem NeedTasks;
    private static OptionItem Uses;
    private enum OptionName { WhiteHackerNeedTasks, WhiteHackerUses }
    private static void SetupOptionItem()
    {
        NeedTasks = IntegerOptionItem.Create(RoleInfo, 10, OptionName.WhiteHackerNeedTasks, new(0, 30, 1), 5, false)
            .SetValueFormat(OptionFormat.Pieces);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.WhiteHackerUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    private int remaining;
    private bool selecting;
    private bool fresh;
    private byte targetId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(targetId);
    }
    public override void ReceiveRPC(MessageReader reader) => (remaining, targetId) = (reader.ReadInt32(), reader.ReadByte());

    private bool Ready => IsTaskFinished || MyTaskState.CompletedTasksCount >= NeedTasks.GetInt();
    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || remaining <= 0 || !Ready) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            Reply(GetString("WhiteHackerStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive())
        {
            Reply(GetString("WhiteHackerCancel"));
            return true;
        }
        targetId = votedFor.PlayerId;
        fresh = true;
        remaining--;
        SendRPC();
        Reply(string.Format(GetString("WhiteHackerSelected"), RoleTools.Name(targetId)));
        Utils.NotifyRoles(isForMeeting: true, SpecifySeer: Player);
        return true;
    }
    public override void OnStartMeeting() => selecting = false;
    public override void AfterMeetingTasks()
    {
        if (fresh) { fresh = false; return; }
        targetId = byte.MaxValue;
        SendRPC();
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!isForMeeting || !Is(seer) || !Player.IsAlive() || seen.PlayerId != targetId) return "";
        var room = PlayerState.GetByPlayerId(targetId).LastRoom;
        var text = room == null ? GetString("WhiteHackerNoRoom") : DestroyableSingleton<TranslationController>.Instance.GetString(room.RoomId);
        return Utils.ColorString(Palette.LightBlue, $"<size=70%>@{text}</size>");
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 && Ready ? Color.cyan : Color.gray, $"({remaining})");
}
