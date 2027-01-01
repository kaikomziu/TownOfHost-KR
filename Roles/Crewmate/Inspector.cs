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
/// [TOH-KR] インスペクター。会議で自分に投票してから相手を選ぶと、その人が死んだ次の会議で、死についての情報が 1 つ届く。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Inspector : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Inspector),
            player => new Inspector(player),
            CustomRoles.Inspector,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74400,
            SetupOptionItem,
            "isp",
            "#977b48"
        );
    public Inspector(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { InspectorUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.InspectorUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private bool selecting;
    private byte targetId = byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || targetId != byte.MaxValue || remaining <= 0) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            Reply(GetString("InspectorStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive())
        {
            Reply(GetString("InspectorCancel"));
            return true;
        }
        targetId = votedFor.PlayerId;
        remaining--;
        SendRPC();
        Reply(string.Format(GetString("InspectorSelected"), RoleTools.Name(targetId)));
        return true;
    }

    public override void OnStartMeeting()
    {
        selecting = false;
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || targetId == byte.MaxValue) return;
        var target = Utils.GetPlayerById(targetId);
        if (target == null) { targetId = byte.MaxValue; return; }
        if (target.IsAlive()) return;

        var state = PlayerState.GetByPlayerId(targetId);
        var name = RoleTools.Name(targetId);
        var killer = Utils.GetPlayerById(state.GetRealKiller());
        var list = new List<string>
        {
            string.Format(GetString("InspectorDeathReason"), name, Utils.GetVitalText(targetId)),
            string.Format(GetString("InspectorTeam"), name, GetString(target.GetCustomRole().GetCustomRoleTypes().ToString())),
        };
        if (DeathClock.TryGetSecondsAgo(targetId, out var seconds))
            list.Add(string.Format(GetString("InspectorTime"), name, Mathf.RoundToInt(seconds)));
        if (killer != null && killer.PlayerId != targetId)
        {
            // 明るい色(赤・ピンク・オレンジ・黄・白・紫・水色・ライム・桃・薄い色など)か、暗い色か
            var light = killer.Data.DefaultOutfit.ColorId is 3 or 4 or 5 or 7 or 10 or 11 or 13 or 14 or 17;
            list.Add(string.Format(GetString("InspectorKillerColor"), name, GetString(light ? "InspectorLight" : "InspectorDark")));
            list.Add(string.Format(GetString("InspectorKillerRole"), name, GetString(killer.GetCustomRole().ToString())));
        }
        MeetingMessages.Enqueue(Player.PlayerId, list[IRandom.Instance.Next(list.Count)], RoleTools.Title(RoleInfo));
        targetId = byte.MaxValue;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.cyan : Color.gray, $"({remaining})");
}
