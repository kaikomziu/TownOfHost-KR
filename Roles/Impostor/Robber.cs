using System.Linq;
using AmongUs.GameOptions;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 泥棒。キルした相手のタスクの進みを巻き戻す。SuperNewRoles の Robber から。
/// ホストだけで動かすため、数を指定せず、相手のタスクを全部やり直しにする。
/// </summary>
public sealed class Robber : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Robber),
            player => new Robber(player),
            CustomRoles.Robber,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            44200,
            null,
            "rob"
        );
    public Robber(PlayerControl player) : base(RoleInfo, player) { }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        var target = info.AttemptTarget;
        _ = new LateTask(() => Rewind(target), 1f, "Robber");
    }
    private static void Rewind(PlayerControl target)
    {
        if (target == null || target.Data?.Tasks == null) return;
        var state = target.GetPlayerTaskState();
        if (!state.hasTasks || state.CompletedTasksCount == 0) return;
        // 同じ種類のタスクを配り直すと、進みが最初に戻る
        var ids = target.Data.Tasks.ToArray().Select(t => t.TypeId).ToArray();
        state.CompletedTasksCount = 0;
        target.Data.RpcSetTasks(new Il2CppStructArray<byte>(ids));
        GameData.Instance.RecomputeTaskCounts();
        Logger.Info($"{target.GetNameWithRole()} のタスクを巻き戻した", "Robber");
        Utils.NotifyRoles();
    }
}
