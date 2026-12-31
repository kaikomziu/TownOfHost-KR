using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] バベル。会議中に /babel で話し方の掟を決め、破った人を死なせる。 Aeterna-End-K-not の仕様を参考に作り直した。
/// </summary>
public sealed class Babel : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Babel),
            player => new Babel(player),
            CustomRoles.Babel,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            72900,
            SetupOptionItem,
            "bbl"
        );
    public Babel(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private static OptionItem Forgive;
    private enum OptionName { BabelUses, BabelForgive }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.BabelUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        Forgive = IntegerOptionItem.Create(RoleInfo, 11, OptionName.BabelForgive, new(0, 3, 1), 0, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private const int LongLimit = 10;
    private const float Grace = 4f; // 掟を知らせてから、効き始めるまで

    private static readonly HashSet<Babel> instances = new();
    [TownOfHost.Attributes.GameModuleInitializer]
    public static void InitInstances() => instances.Clear(); // 途中で部屋を抜けた試合の残りを消す
    // 掟は会議全体で 1 つ。最後に決めた人のものが有効
    private static Babel setter;
    private static int mode;
    private static string word = "";
    private static float activeAt;
    private static readonly Dictionary<byte, int> violations = new();

    private int remaining;

    public override void Add()
    {
        instances.Add(this);
        Reset();
    }
    public override void OnDestroy()
    {
        instances.Remove(this);
        Reset();
    }
    public override void OnStartMeeting() => Reset();
    public override void AfterMeetingTasks() => Reset();
    private static void Reset()
    {
        setter = null;
        mode = 0;
        word = "";
        violations.Clear();
    }

    public static void OnCommand(PlayerControl player, string[] args)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        var role = instances.FirstOrDefault(x => x.Player == player);
        if (role == null) return;
        var title = RoleTools.Title(RoleInfo);
        if (!GameStates.IsMeeting || !player.IsAlive()) { RoleTools.Tell(player, title, GetString("BabelNotNow")); return; }
        if (args.Length < 2 || !int.TryParse(args[1], out var n) || n < 0 || n > 6)
        {
            RoleTools.Tell(player, title, GetString("BabelHelp"));
            return;
        }
        if (n == 0)
        {
            if (mode == 0) return;
            Reset();
            Utils.SendMessage(GetString("BabelOff"), byte.MaxValue, title);
            return;
        }
        if (role.remaining <= 0) { RoleTools.Tell(player, title, GetString("BabelNoUses")); return; }
        var newWord = n == 6 ? string.Join(" ", args.Skip(2)).Trim() : "";
        if (n == 6 && newWord.Length == 0) { RoleTools.Tell(player, title, GetString("BabelHelp")); return; }
        setter = role;
        mode = n;
        word = newWord;
        violations.Clear();
        activeAt = Time.time + Grace;
        var rule = n == 6 ? string.Format(GetString("BabelRule6"), word) : GetString($"BabelRule{n}");
        Utils.SendMessage(string.Format(GetString("BabelAnnounce"), rule), byte.MaxValue, title);
    }

    /// <summary>会議中の発言を調べる(ホストだけ)</summary>
    public static void OnChat(PlayerControl speaker, string text)
    {
        if (!AmongUsClient.Instance.AmHost || mode == 0 || !GameStates.IsMeeting || Time.time < activeAt) return;
        if (speaker == null || !speaker.IsAlive() || speaker.Is(CustomRoleTypes.Impostor)) return;
        if (MeetingHud.Instance == null || MeetingHud.Instance.state is MeetingHud.MeetingStates.Results or MeetingHud.MeetingStates.Proceeding) return;
        text = text.Trim();
        if (text.Length == 0 || text.StartsWith("/") || !Breaks(text)) return;
        var role = setter;
        if (role == null || !role.Player.IsAlive() || role.remaining <= 0) return;

        violations.TryGetValue(speaker.PlayerId, out var count);
        violations[speaker.PlayerId] = ++count;
        var title = RoleTools.Title(RoleInfo);
        if (count <= Forgive.GetInt()) { RoleTools.Tell(speaker, title, GetString("BabelWarn")); return; }

        role.remaining--;
        role.SendRPC();
        var target = speaker;
        _ = new LateTask(() =>
        {
            if (!GameStates.IsMeeting || !target.IsAlive()) return;
            Guesser.KillInMeeting(role.Player, target, CustomDeathReason.Censored, GetString("Babel"), title);
        }, 0.5f, "BabelKill");
    }
    private static bool Breaks(string text) => mode switch
    {
        1 => text.Any(c => c is >= 'ぁ' and <= 'ゖ'),
        2 => text.Any(c => c is >= 'ァ' and <= 'ヺ' or >= 'ｦ' and <= 'ﾟ'),
        3 => text.Any(c => c is >= '一' and <= '鿿' or '々'),
        4 => text.Any(char.IsDigit),
        5 => text.Length > LongLimit,
        6 => text.Contains(word, System.StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
