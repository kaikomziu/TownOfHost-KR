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
/// [TOH-KR] ニムロッド。会議中に自分に投票してから相手を選んでおくと、自分が追放されたときに道連れにする。
/// </summary>
public sealed class Nimrod : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Nimrod),
            player => new Nimrod(player),
            CustomRoles.Nimrod,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            73100,
            SetupOptionItem,
            "nmr",
            "#c96a3a"
        );
    public Nimrod(PlayerControl player) : base(RoleInfo, player)
    { }

    private static void SetupOptionItem() { }
    private byte designated = byte.MaxValue;

    private bool selecting;

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId || !(true)) return false;
            selecting = true;
            Reply(GetString("NimrodStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive() || votedFor.Is(CustomRoles.GM))
        {
            Reply(GetString("VotePickCancel"));
            return true;
        }
        designated = votedFor.PlayerId;
        SendRPC();
        Reply(string.Format(GetString("NimrodSet"), votedFor.Data.PlayerName));
        return true;
    }
    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    public override void OnStartMeeting() => selecting = false;
    /// <summary>追放されたときに道連れにする相手(いなければ null)</summary>
    public PlayerControl Designated
    {
        get
        {
            var target = designated == byte.MaxValue ? null : Utils.GetPlayerById(designated);
            return target != null && target.IsAlive() && !Main.AfterMeetingDeathPlayers.ContainsKey(target.PlayerId) ? target : null;
        }
    }
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(designated);
    }
    public override void ReceiveRPC(MessageReader reader) => designated = reader.ReadByte();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && Player.IsAlive() && seen.PlayerId == designated ? Utils.ColorString(RoleInfo.RoleColor, "➹") : "";
    }
}
