using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ヴァルチャー。死体の通報ボタンで死体を食べる(会議は開かれない)。決めた数を食べると単独勝利。
/// 役職の案は SuperNewRoles の Vulture(元は The Other Roles)から(コードは新しく作ったもの)。
/// ホストだけが MOD を入れる作りなので死体は消せない。食べた死体は、誰も通報できなくなる。
/// </summary>
public sealed class Vulture : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Vulture),
            player => new Vulture(player),
            CustomRoles.Vulture,
            () => OptionCanVent.GetBool() ? RoleTypes.Engineer : RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            51000,
            SetupOptionItem,
            "vu",
            "#a36d3a"
        );
    public Vulture(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        eatCount = 0;
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
    }
    private static OptionItem OptionEatCount;
    private static OptionItem OptionCanVent;
    private static OptionItem OptionShowArrows;
    enum OptionName
    {
        VultureEatCount,
        VultureShowArrows
    }
    private static void SetupOptionItem()
    {
        OptionEatCount = IntegerOptionItem.Create(RoleInfo, 10, OptionName.VultureEatCount, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Pieces);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 11, GeneralOption.CanVent, true, false);
        OptionShowArrows = BooleanOptionItem.Create(RoleInfo, 12, OptionName.VultureShowArrows, true, false);
    }

    /// <summary>食べられた死体。もう通報できない</summary>
    private static readonly HashSet<byte> eaten = new();
    /// <summary>まだ残っている死体の場所(矢印用)</summary>
    private static readonly Dictionary<byte, Vector2> bodies = new();
    private int eatCount;
    private string arrows = "";

    [GameModuleInitializer]
    public static void Init()
    {
        eaten.Clear();
        bodies.Clear();
    }

    private void OnMurderPlayerOthers(MurderInfo info)
    {
        var target = info.AttemptTarget;
        bodies[target.PlayerId] = target.transform.position;
    }

    /// <summary>
    /// 死体が通報された時に呼ぶ(ホストだけ)。true なら会議を開かない。
    /// </summary>
    public static bool BlockReport(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (eaten.Contains(target.PlayerId)) return true;
        if (reporter.GetRoleClass() is not Vulture vulture) return false;
        vulture.Eat(target.PlayerId);
        return true;
    }
    private void Eat(byte targetId)
    {
        eaten.Add(targetId);
        bodies.Remove(targetId);
        eatCount++;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} が死体を食べた({eatCount}/{OptionEatCount.GetInt()})", "Vulture");
        Player.KillFlash();
        if (eatCount >= OptionEatCount.GetInt())
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Vulture);
            CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        }
        Utils.NotifyRoles();
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(eatCount);
    }
    public override void ReceiveRPC(MessageReader reader) => eatCount = reader.ReadInt32();

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = 0f;
        AURoleOptions.EngineerInVentMaxTime = 0f;
    }
    // 会議が開くと死体は片付く
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        bodies.Clear();
        arrows = "";
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !OptionShowArrows.GetBool()) return;
        var next = !Player.IsAlive() ? "" : string.Concat(bodies.Values.Select(GetArrow));
        if (next == arrows) return;
        arrows = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    private string GetArrow(Vector2 position)
    {
        var dir = position - (Vector2)Player.transform.position;
        if (dir.magnitude < 2) return "・";
        // 上を 0 番にして、時計回りに 45 度ずつ
        var angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        return "↑↗→↘↓↙←↖".Substring(Mathf.RoundToInt(angle / 45f + 8) % 8, 1);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || arrows == "") return "";
        return Utils.ColorString(RoleInfo.RoleColor, arrows);
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({eatCount}/{OptionEatCount.GetInt()})");
}
