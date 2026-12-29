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
/// [TOH-KR] ラビット。タスクを終えると、インポスターのいる方向がわかる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Rabbit : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Rabbit),
            player => new Rabbit(player),
            CustomRoles.Rabbit,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61500,
            null,
            "rab5",
            "#ffafcc"
        );
    public Rabbit(PlayerControl player) : base(RoleInfo, player)
    { }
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
        var list = Main.AllAlivePlayerControls.Where(p => p.Is(CustomRoleTypes.Impostor)).ToArray();
        if (list.Length == 0) return true;
        var target = list[IRandom.Instance.Next(list.Length)];
        Show(string.Format(GetString("RabbitResult"), RoleTools.Arrow(Player.transform.position, target.transform.position)));
        return true;
    }

}
