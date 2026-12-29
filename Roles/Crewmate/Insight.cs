using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] インサイト。タスクを終えるたびに、誰か 1 人の役職がわかる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Insight : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Insight),
            player => new Insight(player),
            CustomRoles.Insight,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61600,
            null,
            "ins6",
            "#bde0fe"
        );
    public Insight(PlayerControl player) : base(RoleInfo, player)
    { }
    private readonly HashSet<byte> known = new();
    private string note = "";
    private int noteId;
    private void Show(string text, float seconds = 8f)
    {
        note = text;
        SendNote();
        Utils.NotifyRoles(SpecifySeer: Player);
        var current = ++noteId;
        _ = new LateTask(() =>
        {
            if (current != noteId) return;
            note = "";
            SendNote();
            Utils.NotifyRoles(SpecifySeer: Player);
        }, seconds, "RoleNote");
    }
    private void SendNote()
    {
        using var sender = CreateSender();
        sender.Writer.Write(note);
    }
    public override void ReceiveRPC(MessageReader reader) => note = reader.ReadString();
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && note != "" ? $"\n<color=#ffffff>{note}</color>" : "";
    }
    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        var list = Main.AllAlivePlayerControls.Where(p => p.PlayerId != Player.PlayerId && !known.Contains(p.PlayerId)).ToArray();
        if (list.Length == 0) return true;
        var target = list[IRandom.Instance.Next(list.Length)];
        known.Add(target.PlayerId);
        Show(string.Format(GetString("InsightResult"), RoleTools.Name(target.PlayerId), GetString(target.GetCustomRole().ToString())), 10f);
        return true;
    }

}
