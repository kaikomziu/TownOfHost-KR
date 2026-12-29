using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] 狂信者。最初からインポスターがわかるマッドメイト。</summary>
public sealed class Fanatic : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Fanatic),
            player => new Fanatic(player),
            CustomRoles.Fanatic,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Madmate,
            64900,
            null,
            "fnt",
            introSound: () => GetIntroSound(RoleTypes.Impostor)
        );
    public Fanatic(PlayerControl player) : base(RoleInfo, player)
    { }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && seen.Is(CustomRoleTypes.Impostor) ? Utils.ColorString(Palette.ImpostorRed, "◆") : "";
    }
}
