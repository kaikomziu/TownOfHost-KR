using System.Collections.Generic;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 遺言伝達者。倒されて間もない死体を自分で通報すると、犯人の手がかりが届く。
/// SuperNewRoles の DyingMessenger から。
/// </summary>
public sealed class DyingMessenger : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(DyingMessenger),
            player => new DyingMessenger(player),
            CustomRoles.DyingMessenger,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            44000,
            SetupOptionItem,
            "dym",
            "#bfa3ff"
        );
    public DyingMessenger(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem RoleTime;
    private static OptionItem ColorTime;
    private enum OptionName { DyingMessengerRoleTime, DyingMessengerColorTime }
    private static void SetupOptionItem()
    {
        RoleTime = IntegerOptionItem.Create(RoleInfo, 10, OptionName.DyingMessengerRoleTime, new(0, 60, 1), 20, false)
            .SetValueFormat(OptionFormat.Seconds);
        ColorTime = IntegerOptionItem.Create(RoleInfo, 11, OptionName.DyingMessengerColorTime, new(0, 60, 1), 2, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    // 明るい色の番号(ピンク・オレンジ・黄・白・水色・黄緑・ローズ・バナナ・コーラル)
    private static readonly HashSet<int> LightColors = new() { 3, 4, 5, 7, 10, 11, 13, 14, 17 };

    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost || target == null || reporter.PlayerId != Player.PlayerId) return;
        if (!DeathClock.TryGetSecondsAgo(target.PlayerId, out var seconds)) return;
        var killer = Utils.GetPlayerById(PlayerState.GetByPlayerId(target.PlayerId).RealKiller.Item2);
        if (killer == null || killer.PlayerId == target.PlayerId) return;

        var lines = new List<string>();
        if (seconds <= RoleTime.GetInt())
            lines.Add(string.Format(GetString("DyingMessengerRole"), Utils.GetRoleName(killer.GetCustomRole())));
        if (seconds <= ColorTime.GetInt())
            lines.Add(string.Format(GetString("DyingMessengerColor"),
                GetString(LightColors.Contains(killer.Data.DefaultOutfit.ColorId) ? "DyingMessengerLight" : "DyingMessengerDark")));
        if (lines.Count == 0) return;
        MeetingMessages.Enqueue(Player.PlayerId, string.Join("\n", lines), RoleTools.Title(RoleInfo));
    }
}
