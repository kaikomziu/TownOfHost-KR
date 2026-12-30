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
/// [TOH-KR] ヤンヤンガー。キルボタンで 2 人に陰と陽の印を付ける。印の 2 人が近づくと両方死ぬ。印が 2 つそろった後は普通にキルできる。印は会議で消える。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class YinYanger : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(YinYanger),
            player => new YinYanger(player),
            CustomRoles.YinYanger,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            72600,
            SetupOptionItem,
            "yyg"
        );
    public YinYanger(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem MarkCooldown;
    private static OptionItem KillCooldown;
    private enum OptionName { YinYangerMarkCooldown }
    private static void SetupOptionItem()
    {
        MarkCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.YinYangerMarkCooldown, new(2.5f, 60f, 2.5f), 12.5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        KillCooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private const float TouchRange = 1.5f;
    private readonly List<byte> marked = new();

    public float CalculateKillCooldown() => marked.Count < 2 ? MarkCooldown.GetFloat() : KillCooldown.GetFloat();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        var (killer, target) = info.AttemptTuple;
        if (marked.Count >= 2) return;
        info.DoKill = false;
        if (marked.Contains(target.PlayerId) || target.Is(CustomRoleTypes.Impostor)) return;
        marked.Add(target.PlayerId);
        SendRPC();
        killer.ResetKillCooldown();
        killer.SyncSettings();
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || marked.Count < 2 || !Player.IsAlive()) return;
        var a = Utils.GetPlayerById(marked[0]);
        var b = Utils.GetPlayerById(marked[1]);
        if (a == null || b == null || !a.IsAlive() || !b.IsAlive())
        {
            Clear(); // どちらかが先に死んだら、付け直せる
            return;
        }
        if (!RoleTools.CanMove(a) || !RoleTools.CanMove(b)) return;
        if (Vector2.Distance(a.GetTruePosition(), b.GetTruePosition()) > TouchRange) return;
        SnrTools.Kill(Player, a, CustomDeathReason.YinYang);
        SnrTools.Kill(Player, b, CustomDeathReason.YinYang);
        Clear();
    }
    private void Clear()
    {
        if (marked.Count == 0) return;
        marked.Clear();
        SendRPC();
        ResetCooldown();
        if (!GameStates.IsMeeting) Utils.NotifyRoles(SpecifySeer: Player);
    }
    private void ResetCooldown()
    {
        Player.ResetKillCooldown();
        Player.SyncSettings();
    }
    public override void OnStartMeeting() => Clear();
    public override void AfterMeetingTasks() => ResetCooldown();

    private void SendRPC()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        using var sender = CreateSender();
        sender.Writer.Write((byte)marked.Count);
        foreach (var id in marked) sender.Writer.Write(id);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        marked.Clear();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++) marked.Add(reader.ReadByte());
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !isForMeeting && marked.Contains(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "☯") : "";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(Palette.ImpostorRed, $"({marked.Count}/2)");
}
