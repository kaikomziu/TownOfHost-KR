using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] 共有者。2 人 1 組で、お互いがわかる。</summary>
public sealed class Mason : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Mason),
            player => new Mason(player),
            CustomRoles.Mason,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            64400,
            null,
            "mason",
            "#f2a65a",
            assignInfo: new RoleAssignInfo(CustomRoles.Mason, CustomRoleTypes.Crewmate)
            {
                AssignCountRule = new(2, 2, 2)
            }
        );
    public Mason(PlayerControl player) : base(RoleInfo, player)
    { }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && seen.Is(CustomRoles.Mason) ? Utils.ColorString(RoleInfo.RoleColor, "∞") : "";
    }
}
