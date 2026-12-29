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

/// <summary>[TOH-KR] ダークキラー。キルクールは短いが、停電中しかキルできない。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class DarkKiller : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(DarkKiller),
            player => new DarkKiller(player),
            CustomRoles.DarkKiller,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            65700,
            SetupOptionItem,
            "dkk"
        );
    public DarkKiller(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        if (!Utils.IsActive(SystemTypes.Electrical)) info.DoKill = false;
    }
}
