using AmongUs.GameOptions;
using Hazel;

namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] ゲームの途中で、相手をキルボタンを持つ役職(シェリフなど)に変えるための処理。
/// 本人の画面だけを、インポスターに上書きする。やり方は SuperNewRoles の SHR(SetSelfRole)から。
/// </summary>
public static class RoleChanger
{
    public static void GiveKillButton(PlayerControl target)
    {
        if (!AmongUsClient.Instance.AmHost || target == null || target.AmOwner) return;
        var clientId = target.GetClientId();
        if (clientId < 0) return;
        // 本物のインポスターは、本人の画面ではクルーに見せる
        foreach (var other in Main.AllPlayerControls)
        {
            if (other == target || other.Data.IsDead || other.Data.Role == null || !other.Data.Role.IsImpostor) continue;
            Send(other, RoleTypes.Scientist, clientId);
        }
        Send(target, RoleTypes.Impostor, clientId);
    }
    private static void Send(PlayerControl subject, RoleTypes role, int clientId)
    {
        var writer = AmongUsClient.Instance.StartRpcImmediately(subject.NetId, (byte)RpcCalls.SetRole, SendOption.Reliable, clientId);
        writer.Write((ushort)role);
        writer.Write(true); // 配役済みでも上書きする
        AmongUsClient.Instance.FinishRpcImmediately(writer);
    }
}
