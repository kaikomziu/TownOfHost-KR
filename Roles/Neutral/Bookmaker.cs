using AmongUs.GameOptions;
using Hazel;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// ブックメーカー(Town Of Host-P-P から移植)
/// 会議で自投票 → 予想モード。次に投票した人を「この会議で追放される人」として予想する(その投票は数えない)。
/// 予想が当たった回数が規定数に達すると単独勝利。
/// 本家には単独勝利の優先度の仕組みが無いため、優先度の設定は移していない。
/// </summary>
public sealed class Bookmaker : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Bookmaker),
            player => new Bookmaker(player),
            CustomRoles.Bookmaker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            57400,
            SetupOptionItem,
            "bkm",
            "#c9a227"
        );
    public Bookmaker(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        NeedHits = OptionNeedHits.GetInt();
        Hits = 0;
        PredictionId = byte.MaxValue;
        predictMode = false;
    }
    private static OptionItem OptionNeedHits;
    private static int NeedHits;

    int Hits;
    /// <summary>この会議での予想(追放されると思う人)</summary>
    byte PredictionId;
    /// <summary>自投票して予想モードに入っているか</summary>
    bool predictMode;

    enum OptionName
    {
        BookmakerNeedHits
    }
    private static void SetupOptionItem()
    {
        OptionNeedHits = IntegerOptionItem.Create(RoleInfo, 10, OptionName.BookmakerNeedHits, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }
    private void SendRPC()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        using var sender = CreateSender();
        sender.Writer.Write(Hits);
        sender.Writer.Write(PredictionId);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        Hits = reader.ReadInt32();
        PredictionId = reader.ReadByte();
    }

    public override void OnStartMeeting() => predictMode = false;

    // votedFor が null のときはスキップ
    public override bool CheckVoteAsVoter(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return true;

        if (votedFor != null && votedFor.PlayerId == Player.PlayerId)
        {
            predictMode = !predictMode;
            // もう一度自投票すると予想をやめて、そのまま自分への投票になる
            if (!predictMode) return true;
            Utils.SendMessage(GetString("BookmakerModeOn"), Player.PlayerId);
            return false;
        }
        if (!predictMode) return true;

        predictMode = false;
        if (votedFor == null)
        {
            Utils.SendMessage(GetString("VoteSkillFin"), Player.PlayerId);
            return false;
        }
        if (votedFor.IsAlive())
        {
            PredictionId = votedFor.PlayerId;
            Utils.SendMessage(string.Format(GetString("BookmakerPredicted"), ForkUtils.GetPlayerColor(votedFor.PlayerId)), Player.PlayerId, removeTags: false);
            Logger.Info($"{Player.GetNameWithRole()} の予想: {votedFor.GetNameWithRole()}", "Bookmaker");
            SendRPC();
        }
        return false;
    }

    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (!Player.IsAlive() || exiled == null) return;
        if (PredictionId == byte.MaxValue || exiled.PlayerId != PredictionId) return;

        Hits++;
        Logger.Info($"{Player.GetNameWithRole()} 予想的中 {Hits}/{NeedHits}", "Bookmaker");
        SendRPC();

        if (Hits < NeedHits || DecidedWinner) return;
        if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default) return;
        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Bookmaker);
        CustomWinnerHolder.WinnerIds.Add(Player.PlayerId);
        DecidedWinner = true;
    }
    public override void AfterMeetingTasks()
    {
        PredictionId = byte.MaxValue;
        SendRPC();
    }

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({Hits}/{NeedHits})");
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return isForMeeting && PredictionId != byte.MaxValue && seen.PlayerId == PredictionId
            ? Utils.ColorString(RoleInfo.RoleColor, "$") : "";
    }
}
