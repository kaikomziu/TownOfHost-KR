using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

/// <summary>移植した役職が使う小さな補助(Town Of Host-P-P から移植)</summary>
public static class ForkUtils
{
    /// <summary>そのプレイヤーの色を付けた名前</summary>
    public static string GetPlayerColor(byte playerId)
    {
        var pc = Utils.GetPlayerById(playerId);
        if (pc == null) return "";
        var name = Main.AllPlayerNames.TryGetValue(playerId, out var n) ? n : pc.Data.PlayerName;
        return Utils.ColorString(Main.PlayerColors[playerId], name);
    }

    /// <summary>同じ陣営の味方かどうか</summary>
    public static bool IsTeammate(PlayerControl player, PlayerControl target)
    {
        var role = player.GetCustomRole();
        var targetRole = target.GetCustomRole();
        if (role.IsImpostor() || role is CustomRoles.Egoist)
            return targetRole.IsImpostor() || targetRole is CustomRoles.Egoist;
        if (role is CustomRoles.Jackal) return targetRole is CustomRoles.Jackal;
        return false;
    }
}
