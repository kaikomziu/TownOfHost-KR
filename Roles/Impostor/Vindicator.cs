using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ヴィンディケーター。会議の投票が追加の票になる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Vindicator : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Vindicator),
            player => new Vindicator(player),
            CustomRoles.Vindicator,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            63400,
            SetupOptionItem,
            "vin24"
        );
    public Vindicator(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem VindicatorVotes;
    private enum OptionName { VindicatorVotes }
    private static void SetupOptionItem()
    {
        VindicatorVotes = IntegerOptionItem.Create(RoleInfo, 10, OptionName.VindicatorVotes, new(1, 5, 1), 2, false)
            .SetValueFormat(OptionFormat.Votes);
    }
    public override (byte? votedForId, int? numVotes, bool doVote) ModifyVote(byte voterId, byte sourceVotedForId, bool isIntentional)
    {
        var (votedForId, numVotes, doVote) = base.ModifyVote(voterId, sourceVotedForId, isIntentional);
        if (voterId == Player.PlayerId) numVotes = 1 + VindicatorVotes.GetInt();
        return (votedForId, numVotes, doVote);
    }
}
