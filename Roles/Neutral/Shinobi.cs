using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 忍び。試合の終わりに生きていて、一度も自分に票が入っていなければ、勝利を乗っ取る。会議で自分に投票すると、その会議の自分への票を 1 回だけ消せる。
/// </summary>
public sealed class Shinobi : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Shinobi),
            player => new Shinobi(player),
            CustomRoles.Shinobi,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            74000,
            SetupOptionItem,
            "snb",
            "#4f6d7a"
        );
    public Shinobi(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static void SetupOptionItem() { }
    private bool used;
    private bool hiding;
    private bool voted;

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || used || voted || votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
        used = hiding = true;
        SendRPC();
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo), GetString("ShinobiHidden"));
        return true;
    }
    /// <summary>開票の直前に呼ぶ(ホストだけ)</summary>
    public void CheckVotes(MeetingVoteManager manager)
    {
        foreach (var vote in manager.AllVotes.Values)
        {
            if (vote.VotedFor != Player.PlayerId || vote.Voter == Player.PlayerId || vote.NumVotes <= 0) continue;
            if (hiding) vote.DoVote(MeetingVoteManager.Skip, 0);
            else voted = true;
        }
        hiding = false;
        SendRPC();
    }
    public bool CanSteal() => Player.IsAlive() && !voted;
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(used);
        sender.Writer.Write(voted);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        used = reader.ReadBoolean();
        voted = reader.ReadBoolean();
    }
    public override string GetProgressText(bool comms = false)
        => voted ? Utils.ColorString(Color.gray, "(✖)") : Utils.ColorString(RoleInfo.RoleColor, used ? "(○)" : "(○1)");
}
