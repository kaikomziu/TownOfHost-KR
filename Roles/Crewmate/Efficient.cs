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
/// [TOH-KR] 効率厨。タスクを 1 つ終えると、ときどきもう 1 つ終わる。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Efficient : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Efficient),
            player => new Efficient(player),
            CustomRoles.Efficient,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            74500,
            SetupOptionItem,
            "eff",
            "#a68b96"
        );
    public Efficient(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem Chance;
    private enum OptionName { EfficientChance }
    private static void SetupOptionItem()
    {
        Chance = IntegerOptionItem.Create(RoleInfo, 10, OptionName.EfficientChance, new(5, 100, 5), 20, false)
            .SetValueFormat(OptionFormat.Percent);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }

    private bool extra;

    public override bool OnCompleteTask()
    {
        // 自分で進めた分では、もう一度抽選しない
        if (!AmongUsClient.Instance.AmHost || extra || !Player.IsAlive()) return true;
        if (IRandom.Instance.Next(100) >= Chance.GetInt()) return true;
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInTask || !Player.IsAlive()) return;
            var rest = new List<uint>();
            foreach (var task in Player.Data.Tasks)
                if (!task.Complete) rest.Add(task.Id);
            if (rest.Count == 0) return;
            extra = true;
            Player.RpcCompleteTask(rest[IRandom.Instance.Next(rest.Count)]);
            extra = false;
            Player.KillFlash();
            Logger.Info($"{Player.GetNameWithRole()} のタスクがもう 1 つ終わった", "Efficient");
        }, 0.5f, "Efficient");
        return true;
    }
}
