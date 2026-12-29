using System.Collections.Generic;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] 警察医。会議が開くと、前の会議のあとに倒された人の推定死亡時刻が本人にだけ届く。
/// SuperNewRoles の PoliceSurgeon から(携帯バイタルと再送は未移植)。
/// </summary>
public sealed class PoliceSurgeon : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(PoliceSurgeon),
            player => new PoliceSurgeon(player),
            CustomRoles.PoliceSurgeon,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            43900,
            SetupOptionItem,
            "pos",
            "#7fa7ff"
        );
    public PoliceSurgeon(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Margin;
    private enum OptionName { PoliceSurgeonMargin }
    private static void SetupOptionItem()
    {
        Margin = IntegerOptionItem.Create(RoleInfo, 10, OptionName.PoliceSurgeonMargin, new(0, 15, 1), 5, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<byte> reported = new(); // 一度知らせた人

    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        var lines = new List<string>();
        foreach (var p in Main.AllPlayerControls)
        {
            if (p.IsAlive() || !DeathClock.TryGetSecondsAgo(p.PlayerId, out var seconds) || !reported.Add(p.PlayerId)) continue;
            var margin = Margin.GetInt();
            var shown = Mathf.Max(0, Mathf.RoundToInt(seconds) + (margin > 0 ? IRandom.Instance.Next(margin * 2 + 1) - margin : 0));
            lines.Add(string.Format(GetString("PoliceSurgeonLine"), RoleTools.Name(p.PlayerId), shown));
        }
        var text = lines.Count > 0 ? string.Join("\n", lines) : GetString("PoliceSurgeonNone");
        MeetingMessages.Enqueue(Player.PlayerId, text, RoleTools.Title(RoleInfo));
    }
}
