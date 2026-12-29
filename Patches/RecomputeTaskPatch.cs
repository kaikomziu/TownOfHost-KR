using TownOfHost.Roles.Core;
using HarmonyLib;

namespace TownOfHost
{
    [HarmonyPatch(typeof(GameData), nameof(GameData.RecomputeTaskCounts))]
    class CustomTaskCountsPatch
    {
        public static bool Prefix(GameData __instance)
        {
            __instance.TotalTasks = 0;
            __instance.CompletedTasks = 0;
            foreach (var p in __instance.AllPlayers)
            {
                if (p == null) continue;
                var hasTasks = Utils.HasTasks(p) && PlayerState.GetByPlayerId(p.PlayerId).GetTaskState().AllTasksCount > 0;
                if (hasTasks)
                {
                    // if (p.Tasks == null)
                    // {
                    //     Logger.warn("警告:" + p.PlayerName + "のタスクがnullです");
                    //     continue;//これより下を実行しない
                    // }
                    foreach (var task in p.Tasks)
                    {
                        __instance.TotalTasks++;
                        if (task.Complete) __instance.CompletedTasks++;
                    }
                }
            }

            // [TOH-KR] ウォーカーの「部屋へ行くタスク」も数える
            foreach (var pc in Main.AllPlayerControls)
            {
                if (pc.GetRoleClass() is not Roles.Crewmate.Walker walker || !Utils.HasTasks(pc.Data)) continue;
                __instance.TotalTasks += walker.TotalRooms;
                __instance.CompletedTasks += walker.DoneRooms;
            }

            return false;
        }
    }
    [HarmonyPatch(typeof(GameData), nameof(GameData.CompleteTask))]
    class CompleteTaskPatch
    {
        public static void Postfix(GameData __instance)
        {
        }
    }
}