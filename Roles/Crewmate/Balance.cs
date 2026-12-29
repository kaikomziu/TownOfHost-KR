using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 天秤。会議中に自分へ投票してから 2 人に投票すると、その 2 人だけを投票先にして必ずどちらかを追放する。
/// 役職の案は SuperNewRoles の天秤から(コードは新しく作ったもの)。
/// </summary>
public sealed class Balance : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Balance),
            player => new Balance(player),
            CustomRoles.Balance,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            42000,
            SetupOptionItem,
            "bl",
            "#cff100"
        );
    public Balance(PlayerControl player)
    : base(RoleInfo, player)
    {
        remainingUses = OptionMaxUses.GetInt();
    }
    private static OptionItem OptionMaxUses;
    private static OptionItem OptionCanSelectSelf;
    enum OptionName
    {
        BalanceMaxUses,
        BalanceCanSelectSelf
    }
    private static void SetupOptionItem()
    {
        OptionMaxUses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.BalanceMaxUses, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
        OptionCanSelectSelf = BooleanOptionItem.Create(RoleInfo, 11, OptionName.BalanceCanSelectSelf, false, false);
    }

    /// <summary>この会議で天秤にかかっている 2 人。かかっていなければ null</summary>
    private static byte[] pair;
    private int remainingUses;
    private bool selecting;
    private byte first = byte.MaxValue;

    public static bool Active => pair != null;
    public static bool IsTarget(byte id) => pair != null && pair.Contains(id);

    [GameModuleInitializer]
    public static void Init() => pair = null;
    public static void Clear() => pair = null;

    public override void OnStartMeeting()
    {
        pair = null;
        selecting = false;
        first = byte.MaxValue;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remainingUses > 0 ? Color.yellow : Color.gray, $"({remainingUses})");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remainingUses);
    }
    public override void ReceiveRPC(MessageReader reader) => remainingUses = reader.ReadInt32();

    private void Tell(string key, params object[] args)
        => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString(key), args));

    // true を返した投票は取り消され、もう一度投票できる
    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || Active || remainingUses <= 0) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            first = byte.MaxValue;
            Tell("BalanceStart");
            return true;
        }
        // 選んでいる間のスキップは、選ぶのをやめる
        if (votedFor == null)
        {
            selecting = false;
            Tell("BalanceCancel");
            return true;
        }
        var id = votedFor.PlayerId;
        if (id == Player.PlayerId && !OptionCanSelectSelf.GetBool()) { Tell("BalanceNoSelf"); return true; }
        if (!votedFor.IsAlive() || votedFor.Is(CustomRoles.GM)) { Tell("BalanceInvalidTarget"); return true; }
        if (first == byte.MaxValue)
        {
            first = id;
            Tell("BalanceFirst", RoleTools.Name(id));
            return true;
        }
        if (first == id)
        {
            first = byte.MaxValue;
            Tell("BalanceRemoved", RoleTools.Name(id));
            return true;
        }
        var firstPlayer = Utils.GetPlayerById(first);
        if (firstPlayer == null || !firstPlayer.IsAlive())
        {
            first = id;
            Tell("BalanceFirst", RoleTools.Name(id));
            return true;
        }
        Activate(first, id);
        return true;
    }

    // コマンドでも選べる(MOD を入れていない人が打つと、ほかの人のチャットにも見える)
    public static void OnCommand(PlayerControl player, string[] args)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        args = System.Array.FindAll(args, a => a != "");
        if (player.GetRoleClass() is Balance balance) balance.Select(args);
        else RoleTools.Tell(player, RoleTools.Title(RoleInfo), GetString("BalanceNotBalance"));
    }

    private void Select(string[] args)
    {
        if (!GameStates.IsMeeting || MeetingVoteManager.Instance == null) { Tell("BalanceMeetingOnly"); return; }
        if (!Player.IsAlive()) { Tell("BalanceDead"); return; }
        if (Active) { Tell("BalanceAlready"); return; }
        if (remainingUses <= 0) { Tell("BalanceNoUses"); return; }
        if (args.Length is < 2 or > 3) { Tell("BalanceUsage", remainingUses); return; }

        // 先に全部確かめてから反映する
        var targets = new List<byte>(2);
        for (var i = 1; i < args.Length; i++)
        {
            var target = Guesser.FindTarget(args[i], out var error);
            if (target == null) { RoleTools.Tell(Player, RoleTools.Title(RoleInfo), error); return; }
            if (target.PlayerId == Player.PlayerId && !OptionCanSelectSelf.GetBool()) { Tell("BalanceNoSelf"); return; }
            if (!target.IsAlive() || target.Is(CustomRoles.GM)) { Tell("BalanceInvalidTarget"); return; }
            targets.Add(target.PlayerId);
        }
        if (targets.Count == 2)
        {
            if (targets[0] == targets[1]) { Tell("BalanceSame"); return; }
            Activate(targets[0], targets[1]);
            return;
        }
        // 1 人ずつの指定。同じ人をもう一度指定すると外す
        var id = targets[0];
        if (first == id)
        {
            first = byte.MaxValue;
            Tell("BalanceRemoved", RoleTools.Name(id));
        }
        else if (first == byte.MaxValue || Utils.GetPlayerById(first)?.IsAlive() != true)
        {
            first = id;
            Tell("BalanceFirstCommand", RoleTools.Name(id));
        }
        else Activate(first, id);
    }

    private void Activate(byte a, byte b)
    {
        selecting = false;
        pair = new[] { a, b };
        remainingUses--;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} が {a} と {b} を天秤にかけた", "Balance");
        MeetingVoteManager.Instance?.ClearVotesOutside(pair);
        Utils.SendMessage(string.Format(GetString("BalanceAnnounce"), RoleTools.Name(a), RoleTools.Name(b)), title: RoleTools.Title(RoleInfo));
    }

    /// <summary>会議中に対象が死んだら、天秤は取りやめにする</summary>
    public static void OnDiedInMeeting(byte deadId)
    {
        if (!IsTarget(deadId)) return;
        pair = null;
        Utils.SendMessage(GetString("BalanceBroken"), title: RoleTools.Title(RoleInfo));
    }

    /// <summary>天秤にかかった 2 人の得票から追放者を決める。同数なら 2 人のどちらか。成り立たなければ false</summary>
    public static bool TryDecide(IReadOnlyDictionary<byte, int> votes, out byte exiled)
    {
        exiled = byte.MaxValue;
        if (pair == null || pair.Any(id => Utils.GetPlayerById(id)?.IsAlive() != true)) return false;
        var a = votes.TryGetValue(pair[0], out var va) ? va : 0;
        var b = votes.TryGetValue(pair[1], out var vb) ? vb : 0;
        exiled = a > b ? pair[0] : b > a ? pair[1] : pair[IRandom.Instance.Next(2)];
        return true;
    }
}
