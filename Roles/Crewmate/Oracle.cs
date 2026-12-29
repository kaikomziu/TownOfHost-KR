using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 神託者。会議で投票した相手の陣営がわかる。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Oracle : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Oracle),
            player => new Oracle(player),
            CustomRoles.Oracle,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            46700,
            SetupOptionItem,
            "orc",
            "#7aa6ff"
        );
    public Oracle(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private enum OptionName { OracleUses }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.OracleUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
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
        var team = target.Is(CustomRoles.Wolfish) || target.Is(CustomRoles.ModifierHauntedWolf) ? GetString("Impostor")
            : target.Is(CustomRoles.AlphaWolf) ? GetString("Crewmate")
            : target.GetCustomRole().IsImpostorTeam() ? GetString("Impostor")
            : target.Is(CustomRoleTypes.Neutral) ? GetString("Neutral") : GetString("Crewmate");
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString("OracleResult"), RoleTools.Name(sourceVotedForId), team));
        return result;
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
