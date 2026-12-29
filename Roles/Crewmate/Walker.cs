using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] ウォーカー。いつものタスクのほかに、指定された部屋へ行くタスクがある。どちらもクルーのタスク勝利に数える。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Walker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Walker),
            player => new Walker(player),
            CustomRoles.Walker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            45100,
            SetupOptionItem,
            "wlk",
            "#57a0d9"
        );
    public Walker(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Goal;
    private enum OptionName { WalkerGoal }
    private static void SetupOptionItem()
    {
        Goal = IntegerOptionItem.Create(RoleInfo, 10, OptionName.WalkerGoal, new(1, 20, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int done;
    private int target = -1;
    private string arrow = "";

    /// <summary>タスク勝利の数に足す分</summary>
    public int TotalRooms => Goal.GetInt();
    public int DoneRooms => done;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(done);
        sender.Writer.Write(target);
    }
    public override void ReceiveRPC(MessageReader reader) => (done, target) = (reader.ReadInt32(), reader.ReadInt32());

    private void Pick(PlayerControl player)
    {
        var current = player.GetPlainShipRoom();
        var rooms = ShipStatus.Instance.AllRooms.ToArray()
            .Where(r => r.RoomId != SystemTypes.Hallway && (current == null || r.RoomId != current.RoomId) && (int)r.RoomId != target)
            .ToArray();
        if (rooms.Length == 0) return;
        target = (int)rooms[IRandom.Instance.Next(rooms.Length)].RoomId;
        SendRPC();
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active || done >= Goal.GetInt()) return;
        if (target < 0)
        {
            Pick(player);
            GameData.Instance.RecomputeTaskCounts();
            return;
        }
        var room = player.GetPlainShipRoom();
        if (room != null && (int)room.RoomId == target)
        {
            done++;
            if (done < Goal.GetInt()) Pick(player);
            else SendRPC();
            GameData.Instance.RecomputeTaskCounts();
            arrow = "";
            Utils.NotifyRoles(SpecifySeer: Player);
            return;
        }
        var goal = ShipStatus.Instance.AllRooms.ToArray().FirstOrDefault(r => (int)r.RoomId == target);
        if (goal == null || goal.roomArea == null) return;
        var next = RoleTools.Arrow(player.transform.position, goal.roomArea.bounds.center);
        if (next == arrow) return;
        arrow = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || target < 0 || done >= Goal.GetInt()) return "";
        var name = DestroyableSingleton<TranslationController>.Instance.GetString((SystemTypes)target);
        return Utils.ColorString(RoleInfo.RoleColor, $"\n→ {name} {arrow}");
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(done >= Goal.GetInt() ? Color.green : RoleInfo.RoleColor, $"[{done}/{Goal.GetInt()}]");
}
