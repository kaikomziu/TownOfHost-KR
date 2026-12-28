using HarmonyLib;
using Hazel;

using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Patches.ISystemType;

// ベントの出入りを役職に知らせる(Town Of Host-P-P の潜伏者のために移植)
[HarmonyPatch(typeof(VentilationSystem), nameof(VentilationSystem.UpdateSystem))]
public static class VentilationSystemUpdateSystemPatch
{
    public static void Prefix([HarmonyArgument(0)] PlayerControl player, [HarmonyArgument(1)] MessageReader msgReader)
    {
        if (!AmongUsClient.Instance.AmHost || player == null) return;

        VentilationSystem.Operation operation;
        {
            // 本体の読み取り位置を進めないようにコピーから読む
            var newReader = MessageReader.Get(msgReader);
            newReader.ReadUInt16(); // 通し番号
            operation = (VentilationSystem.Operation)newReader.ReadByte();
            newReader.Recycle();
        }
        if (player.GetRoleClass() is ISystemTypeUpdateHook hook)
            hook.UpdateVentilationSystem(player, operation);
    }
}
