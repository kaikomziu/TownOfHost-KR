using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] エレクトリック。タスクを終えると、ランダムな殺人者が少しの間動けなくなる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Electric : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Electric),
            player => new Electric(player),
            CustomRoles.Electric,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            61400,
            SetupOptionItem,
            "ele4",
            "#f9c74f"
        );
    public Electric(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem Duration;
    private enum OptionName { ElectricDuration }
    private static void SetupOptionItem()
    {
        Duration = FloatOptionItem.Create(RoleInfo, 10, OptionName.ElectricDuration, new(1f, 15f, 1f), 3f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override bool OnCompleteTask()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return true;
        var killers = Main.AllAlivePlayerControls
            .Where(p => p.Is(CustomRoleTypes.Impostor) || p.GetRoleClass() is IKiller { IsKiller: true })
            .Where(p => p.PlayerId != Player.PlayerId && Main.AllPlayerSpeed[p.PlayerId] > Main.MinSpeed).ToArray();
        if (killers.Length == 0) return true;
        var target = killers[IRandom.Instance.Next(killers.Length)];
        var speed = Main.AllPlayerSpeed[target.PlayerId];
        Main.AllPlayerSpeed[target.PlayerId] = Main.MinSpeed;
        target.MarkDirtySettings();
        _ = new LateTask(() =>
        {
            Main.AllPlayerSpeed[target.PlayerId] = speed;
            target.MarkDirtySettings();
        }, Duration.GetFloat(), "Electric");
        return true;
    }

}
