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

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] ファインダー。決まった回数キルすると、マッドメイトが誰かわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Finder : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Finder),
            player => new Finder(player),
            CustomRoles.Finder,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            66200,
            SetupOptionItem,
            "fdr"
        );
    public Finder(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Required;
    private enum OptionName { FinderKills }
    private static void SetupOptionItem()
    {
        Required = IntegerOptionItem.Create(RoleInfo, 10, OptionName.FinderKills, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int kills;

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        if (++kills == Required.GetInt()) Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && !Is(seen) && kills >= Required.GetInt() && seen.Is(CustomRoleTypes.Madmate) ? Utils.ColorString(Palette.ImpostorRed, "◇") : "";
    }
}
