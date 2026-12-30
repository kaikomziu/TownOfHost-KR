using TownOfHost.Roles.Core;
using TownOfHost.Roles.Neutral;

namespace TownOfHost.Modules;

/// <summary>[TOH-KR] 会議シェリフ・リモートシェリフが撃てる相手かどうか</summary>
public static class SheriffTarget
{
    public static bool CanKill(PlayerControl target, bool madmate, bool neutral)
    {
        if (Roles.Impostor.Framer.IsFramed(target.PlayerId)) return true; // [TOH-KR] 濡れ衣
        if (target.GetRoleClass() is SchrodingerCat cat)
            return cat.Team switch
            {
                SchrodingerCat.TeamType.Mad => madmate,
                SchrodingerCat.TeamType.Crew or SchrodingerCat.TeamType.None => false,
                _ => neutral,
            };
        return target.GetCustomRole().GetCustomRoleTypes() switch
        {
            CustomRoleTypes.Impostor => true,
            CustomRoleTypes.Madmate => madmate,
            CustomRoleTypes.Neutral => neutral,
            _ => false,
        };
    }
}
