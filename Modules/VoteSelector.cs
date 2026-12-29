namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] 投票で能力を操作する役職。チャットに打たないので、ほかの人に知られない。
/// </summary>
public interface IVoteSelector
{
    /// <summary>投票を能力の操作に使ったら true(その投票は取り消され、もう一度投票できる)</summary>
    bool OnSelectVote(PlayerControl votedFor);
}
