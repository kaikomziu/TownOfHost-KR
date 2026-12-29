using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ネメシス。ほかのインポスターが生きている間はキルできない。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Nemesis : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Nemesis),
            player => new Nemesis(player),
            CustomRoles.Nemesis,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            63200,
            SetupOptionItem,
            "nem22"
        );
    public Nemesis(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        if (Main.AllAlivePlayerControls.Any(p => p.PlayerId != Player.PlayerId && p.Is(CustomRoleTypes.Impostor))) info.DoKill = false;
    }
}
