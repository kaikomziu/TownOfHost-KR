using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] スワッパー。会議中に「/sw」で 2 人を選ぶと、開票のときに 2 人の得票を入れ替える。
/// </summary>
public sealed class Swapper : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Swapper),
            player => new Swapper(player),
            CustomRoles.Swapper,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            41900,
            SetupOptionItem,
            "sw",
            "#863756"
        );
    public Swapper(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        remainingUses = OptionMaxUses.GetInt();
    }
    private static OptionItem OptionMaxUses;
    private static OptionItem OptionCanSelectSelf;
    enum OptionName
    {
        SwapperMaxUses,
        SwapperCanSelectSelf
    }
    private static void SetupOptionItem()
    {
        OptionMaxUses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.SwapperMaxUses, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
        OptionCanSelectSelf = BooleanOptionItem.Create(RoleInfo, 11, OptionName.SwapperCanSelectSelf, false, false);
    }

    private int remainingUses;
    /// <summary>この会議で選んでいる相手(最大 2 人)</summary>
    private readonly List<byte> selected = new(2);

    private static string Title => Utils.ColorString(RoleInfo.RoleColor, $"<b>【{GetString("Swapper")}】</b>");

    private bool selecting;

    public override void OnStartMeeting()
    {
        selected.Clear();
        selecting = false;
    }

    // 自分に投票してから 2 人に順に投票する
    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId || remainingUses <= 0) return false;
            selecting = true;
            selected.Clear();
            Reply(GetString("SwapperVoteStart"));
            return true;
        }
        if (votedFor == null)
        {
            selecting = false;
            selected.Clear();
            Reply(GetString("SwapperVoteCancel"));
            return true;
        }
        Select(new[] { "/sw", votedFor.PlayerId.ToString() });
        if (selected.Count == 2) selecting = false;
        return true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        => Guesser.IdMark(Player, seer, seen ?? seer, isForMeeting);
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remainingUses > 0 ? Color.yellow : Color.gray, $"({remainingUses})");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remainingUses);
    }
    public override void ReceiveRPC(MessageReader reader) => remainingUses = reader.ReadInt32();

    public static void OnCommand(PlayerControl player, string[] args)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        args = System.Array.FindAll(args, a => a != "");
        if (player.GetRoleClass() is Swapper swapper) swapper.Select(args);
        else Send(player, GetString("SwapperNotSwapper"));
    }

    private void Select(string[] args)
    {
        if (!GameStates.IsMeeting || MeetingVoteManager.Instance == null) { Reply(GetString("SwapperMeetingOnly")); return; }
        if (!Player.IsAlive()) { Reply(GetString("SwapperDead")); return; }
        if (remainingUses <= 0) { Reply(GetString("SwapperNoUses")); return; }
        if (args.Length is < 2 or > 3) { Reply(string.Format(GetString("SwapperUsage"), remainingUses)); return; }

        // 先に全部確かめてから反映する(2 人指定の片方だけが通らないように)
        var targets = new List<PlayerControl>(2);
        for (var i = 1; i < args.Length; i++)
        {
            var target = Guesser.FindTarget(args[i], out var error);
            if (target == null) { Reply(error); return; }
            if (target.PlayerId == Player.PlayerId && !OptionCanSelectSelf.GetBool()) { Reply(GetString("SwapperNoSelf")); return; }
            if (!target.IsAlive() || target.Is(CustomRoles.GM)) { Reply(GetString("SwapperInvalidTarget")); return; }
            targets.Add(target);
        }
        if (targets.Count == 2 && targets[0].PlayerId == targets[1].PlayerId) { Reply(GetString("SwapperSameTarget")); return; }

        var next = new List<byte>(selected);
        foreach (var target in targets)
        {
            if (next.Remove(target.PlayerId)) continue;
            if (next.Count >= 2) { Reply(GetString("SwapperFull") + "\n" + Current()); return; }
            next.Add(target.PlayerId);
        }
        selected.Clear();
        selected.AddRange(next);
        Logger.Info($"{Player.GetNameWithRole()} の選択: {string.Join(", ", selected)}", "Swapper");
        Reply(Current());
    }

    private string Current()
    {
        if (selected.Count == 0) return GetString("SwapperNone");
        var names = string.Join(" ⇔ ", selected.ConvertAll(id => Utils.GetPlayerById(id)?.Data?.PlayerName ?? id.ToString()));
        return string.Format(GetString(selected.Count == 2 ? "SwapperReady" : "SwapperOne"), names);
    }

    /// <summary>
    /// 開票の直前に呼ぶ(ホストだけ)。成り立つなら入れ替える 2 人を返し、使える回数を減らす。
    /// </summary>
    public bool TryConsumeSwap(out byte first, out byte second)
    {
        first = second = byte.MaxValue;
        if (!Player.IsAlive() || remainingUses <= 0 || selected.Count != 2) return false;
        foreach (var id in selected)
        {
            var target = Utils.GetPlayerById(id);
            if (target == null || !target.IsAlive()) return false;
        }
        first = selected[0];
        second = selected[1];
        selected.Clear();
        remainingUses--;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} が {first} と {second} の票を入れ替えた(残り{remainingUses})", "Swapper");
        return true;
    }

    private void Reply(string text) => Send(Player, text);
    private static void Send(PlayerControl player, string text)
    {
        // 部屋主宛てはネットに送っても自分に届かないので、画面に直接出す
        if (player.AmOwner) HudManager.Instance.Chat.AddChat(player, $"{Title}\n{text}");
        else Utils.SendMessage(text, player.PlayerId, Title);
    }
}
