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
/// [TOH-KR] マドンナ。会議で自分に投票してから相手を選んで告白すると、2 人が恋人になる。期限までに告白しないと死ぬ。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Madonna : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Madonna),
            player => new Madonna(player),
            CustomRoles.Madonna,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            75800,
            SetupOptionItem,
            "mdn",
            "#f09199"
        );
    public Madonna(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Limit;
    private enum OptionName { MadonnaLimit }
    private static void SetupOptionItem()
    {
        Limit = IntegerOptionItem.Create(RoleInfo, 10, OptionName.MadonnaLimit, new(1, 10, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private bool confessed;
    private bool rejected;
    private bool selecting;
    private int meetings;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(confessed);
        sender.Writer.Write(meetings);
    }
    public override void ReceiveRPC(MessageReader reader) => (confessed, meetings) = (reader.ReadBoolean(), reader.ReadInt32());

    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || confessed) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId) return false;
            selecting = true;
            Reply(GetString("MadonnaStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive())
        {
            Reply(GetString("MadonnaCancel"));
            return true;
        }
        confessed = true;
        SendRPC();
        // 恋人はゲームに 1 組だけ。相手がいる人や、すでに組がある時は断られる
        if (Main.LoversPlayers.Count > 0 || Player.Is(CustomRoles.Lovers) || votedFor.Is(CustomRoles.Lovers))
        {
            rejected = true;
            Reply(string.Format(GetString("MadonnaRejected"), RoleTools.Name(votedFor.PlayerId)));
            return true;
        }
        Cupid.MakeLovers(Player, votedFor);
        return true;
    }
    public override void OnStartMeeting() => selecting = false;
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        if (rejected)
        {
            // 役職の一覧を回している最中なので、変えるのは少し後
            _ = new LateTask(() =>
            {
                Player.RpcSetCustomRole(CustomRoles.Opportunist);
                Utils.NotifyRoles();
            }, 0.2f, "Madonna");
            return;
        }
        if (confessed) return;
        meetings++;
        SendRPC();
        if (meetings >= Limit.GetInt())
            MeetingHudPatch.TryAddAfterMeetingDeathPlayers(CustomDeathReason.Suicide, Player.PlayerId);
    }
    public override string GetProgressText(bool comms = false)
        => confessed ? "" : Utils.ColorString(RoleInfo.RoleColor, $"({meetings}/{Limit.GetInt()})");
}
