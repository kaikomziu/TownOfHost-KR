using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 占い師。会議で投票した相手が人狼かどうかわかる。妖狐を占うと呪い殺す。</summary>
public sealed class FortuneTeller : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(FortuneTeller),
            player => new FortuneTeller(player),
            CustomRoles.FortuneTeller,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            64200,
            SetupOptionItem,
            "ftl",
            "#b97aff"
        );
    public FortuneTeller(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private static OptionItem KillsFox;
    private enum OptionName { FortuneTellerUses, FortuneTellerKillsFox }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.FortuneTellerUses, new(1, 15, 1), 15, false)
            .SetValueFormat(OptionFormat.Times);
        KillsFox = BooleanOptionItem.Create(RoleInfo, 11, OptionName.FortuneTellerKillsFox, true, false);
    }

    private int remaining;
    private bool usedThisMeeting;

    public override void OnStartMeeting() => usedThisMeeting = false;
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        var result = base.ModifyVote(voterId, sourceVotedForId, isIntentional);
        if (!AmongUsClient.Instance.AmHost || !isIntentional || voterId != Player.PlayerId
            || usedThisMeeting || remaining <= 0 || !Player.IsAlive() || sourceVotedForId == Player.PlayerId) return result;
        var target = Utils.GetPlayerById(sourceVotedForId);
        if (target == null) return result;
        usedThisMeeting = true;
        remaining--;
        var wolf = RoleTools.LooksWolf(target);
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo),
            string.Format(GetString(wolf ? "FortuneTellerWolf" : "FortuneTellerHuman"), RoleTools.Name(sourceVotedForId)));
        // 妖狐は占われると、会議の後に死ぬ
        if (KillsFox.GetBool() && target.Is(CustomRoles.Fox))
        {
            target.SetRealKiller(Player);
            MeetingHudPatch.TryAddAfterMeetingDeathPlayers(CustomDeathReason.Spell, target.PlayerId);
        }
        return result;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
