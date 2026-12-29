using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 陰陽師。殺す力を持つ人がわかる。最後まで生き残ると勝利を横取りする。生存人数には数えない。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class OrientalShaman : RoleBase, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(OrientalShaman),
            player => new OrientalShaman(player),
            CustomRoles.OrientalShaman,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            66900,
            SetupOptionItem,
            "osm",
            "#7d6bd1",
            countType: CountTypes.None
        );
    public OrientalShaman(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem OptionCanMakeServant;
    private enum OptionName { OrientalShamanCanMakeServant }
    private static void SetupOptionItem()
        => OptionCanMakeServant = BooleanOptionItem.Create(RoleInfo, 10, OptionName.OrientalShamanCanMakeServant, false, false);

    public bool CanSteal() => Player.IsAlive();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && (seen.Is(CustomRoleTypes.Impostor) || seen.GetRoleClass() is IKiller { IsKiller: true }) ? Utils.ColorString(RoleInfo.RoleColor, "☯") : "";
    }
    private bool madeServant; // [TOH-KR]
    public override void Add()
    {
        if (OptionCanMakeServant.GetBool()) Patches.PetActionManager.Register(Player.PlayerId, MakeServant);
    }
    public override void OnDestroy() => Patches.PetActionManager.Unregister(Player.PlayerId);
    private void MakeServant()
    {
        if (!AmongUsClient.Instance.AmHost || madeServant || GameStates.IsMeeting || !Player.IsAlive()) return;
        var target = Modules.SnrTools.Nearest(Player, 1.8f, p => Modules.SnrTools.CanConvert(p));
        if (target == null) return;
        madeServant = true;
        Modules.SnrTools.Convert(target, CustomRoles.ShermansServant);
    }
}
