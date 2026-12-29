using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] クイックキラー。生存者が多いうちは、キルするとしばらくキルクールがほぼ 0 秒になる。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class QuickKiller : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(QuickKiller),
            player => new QuickKiller(player),
            CustomRoles.QuickKiller,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            45500,
            SetupOptionItem,
            "qk"
        );
    public QuickKiller(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static OptionItem Duration;
    private static OptionItem MinPlayers;
    private enum OptionName { QuickKillerDuration, QuickKillerMinPlayers }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.QuickKillerDuration, new(1f, 10f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
        MinPlayers = IntegerOptionItem.Create(RoleInfo, 12, OptionName.QuickKillerMinPlayers, new(0, 15, 1), 6, false)
            .SetValueFormat(OptionFormat.Players);
    }

    private const float QuickCooldown = 0.5f;
    private bool quick;
    private int generation;

    public float CalculateKillCooldown() => quick ? QuickCooldown : KillCooldown.GetFloat();

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        if (!quick)
        {
            // キルした相手を引く前の人数で数える
            if (Main.AllAlivePlayerControls.Count() < MinPlayers.GetInt()) return;
            quick = true;
            var current = ++generation;
            _ = new LateTask(() => { if (current == generation) Stop(true); }, Duration.GetFloat(), "QuickKiller");
        }
        _ = new LateTask(() =>
        {
            if (!quick || !Player.IsAlive()) return;
            Player.ResetKillCooldown();
            Player.SyncSettings();
            Player.SetKillCooldown(QuickCooldown);
        }, 0.2f, "QuickKillerCooldown");
    }
    private void Stop(bool restart)
    {
        if (!quick) return;
        quick = false;
        generation++;
        Player.ResetKillCooldown();
        Player.SyncSettings();
        if (restart && Player.IsAlive() && GameStates.IsInTask) Player.SetKillCooldown();
    }
    public override void OnStartMeeting() => Stop(false);
}
