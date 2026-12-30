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
/// [TOH-KR] シフター。会議中に自分に投票してから相手を選ぶと、会議の後で役職を入れ替える。インポスター陣営などを選ぶと自分が死ぬ。
/// </summary>
public sealed class Shifter : RoleBase, IVoteSelector
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Shifter),
            player => new Shifter(player),
            CustomRoles.Shifter,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            73500,
            SetupOptionItem,
            "sft",
            "#8fbf8f"
        );
    public Shifter(PlayerControl player) : base(RoleInfo, player)
    { }

    private static void SetupOptionItem() { }
    private byte chosen = byte.MaxValue;

    private bool selecting;

    public bool OnSelectVote(PlayerControl votedFor)
    {
        if (!Player.IsAlive()) return false;
        if (!selecting)
        {
            if (votedFor == null || votedFor.PlayerId != Player.PlayerId || !(true)) return false;
            selecting = true;
            Reply(GetString("ShifterStart"));
            return true;
        }
        selecting = false;
        if (votedFor == null || votedFor.PlayerId == Player.PlayerId || !votedFor.IsAlive() || votedFor.Is(CustomRoles.GM))
        {
            Reply(GetString("VotePickCancel"));
            return true;
        }
        chosen = votedFor.PlayerId;
        Reply(string.Format(GetString("ShifterSet"), votedFor.Data.PlayerName));
        return true;
    }
    private void Reply(string text) => RoleTools.Tell(Player, RoleTools.Title(RoleInfo), text);

    public override void OnStartMeeting()
    {
        selecting = false;
        chosen = byte.MaxValue;
    }
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || chosen == byte.MaxValue) return;
        var id = chosen;
        var self = Player;
        chosen = byte.MaxValue;
        // 会議後の死亡処理が終わってから入れ替える
        _ = new LateTask(() => Shift(self, id), 1.5f, "Shifter");
    }
    private static void Shift(PlayerControl self, byte id)
    {
        var target = Utils.GetPlayerById(id);
        if (!GameStates.IsInTask || self == null || !self.IsAlive() || target == null || !target.IsAlive()) return;
        if (!SnrTools.CanConvert(target))
        {
            SnrTools.Kill(self, self, CustomDeathReason.Misfire);
            return;
        }
        var role = target.GetCustomRole();
        SnrTools.Convert(self, role);
        SnrTools.Convert(target, CustomRoles.Shifter);
    }
}
