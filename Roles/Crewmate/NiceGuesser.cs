using AmongUs.GameOptions;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 会議中に「/bt 色かID 役職」で当てると相手が死に、外すと自分が死ぬ。
/// 判定は Modules/Guesser.cs にまとめてある。
/// </summary>
public sealed class NiceGuesser : RoleBase, IGuesser, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(NiceGuesser),
            player => new NiceGuesser(player),
            CustomRoles.NiceGuesser,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            41500,
            SetupOptionItem,
            "ng",
            "#f5e663"
        );
    public NiceGuesser(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        RemainingShots = OptionShots.GetInt();
    }
    private static OptionItem OptionShots;
    private static OptionItem OptionMultiple;
    enum OptionName
    {
        GuesserShots,
        GuesserMultiplePerMeeting
    }
    private static void SetupOptionItem()
    {
        OptionShots = IntegerOptionItem.Create(RoleInfo, 10, OptionName.GuesserShots, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        OptionMultiple = BooleanOptionItem.Create(RoleInfo, 11, OptionName.GuesserMultiplePerMeeting, true, false);
    }

    public int RemainingShots { get; set; }
    public bool ShotThisMeeting { get; set; }
    public bool CanShootAgain => OptionMultiple.GetBool() || !ShotThisMeeting;

    public GuessMenu Menu { get; } = new();
    public bool OnSelectVote(PlayerControl votedFor) => Menu.OnSelectVote(Player, this, votedFor);
    public override void OnStartMeeting()
    {
        ShotThisMeeting = false;
        Menu.Reset();
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        => Guesser.IdMark(Player, seer, seen ?? seer, isForMeeting);
}
