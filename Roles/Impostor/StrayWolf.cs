using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] はぐれ狼。インポスターだが、ほかのインポスターと互いに分からない。インポスターの人数とは別に入る。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class StrayWolf : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(StrayWolf),
            player => new StrayWolf(player),
            CustomRoles.StrayWolf,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            75200,
            SetupOptionItem,
            "stw",
            "", true, assignInfo: new RoleAssignInfo(CustomRoles.StrayWolf, CustomRoleTypes.Impostor) { AssignCountRule = new(1, 1, 1) }
        );
    public StrayWolf(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Mode;
    private static readonly string[] Modes = { "StrayWolfKillAlways", "StrayWolfKillAfterCheck", "StrayWolfKillNever" };
    private enum OptionName { StrayWolfKillMode }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Mode = StringOptionItem.Create(RoleInfo, 11, OptionName.StrayWolfKillMode, Modes, 1, false);
    }

    /// <summary>この相手との斬り合いを一度止めたか</summary>
    private readonly HashSet<byte> checkedIds = new();

    public float CalculateKillCooldown() => Cooldown.GetFloat();

    /// <summary>仲間同士のキルを止めるなら true。止めた時は、互いの色が分かる</summary>
    private bool Block(PlayerControl killer, PlayerControl target, PlayerControl other)
    {
        var mode = Mode.GetValue();
        if (mode == 0) return false;
        if (checkedIds.Contains(other.PlayerId)) return mode == 2;
        checkedIds.Add(other.PlayerId);
        NameColorManager.Add(killer.PlayerId, target.PlayerId);
        NameColorManager.Add(target.PlayerId, killer.PlayerId);
        Utils.NotifyRoles();
        return true;
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        if (!target.Is(CustomRoleTypes.Impostor) || !Block(killer, target, target)) return;
        info.DoKill = false;
        killer.SetKillCooldown();
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        var (killer, target) = info.AttemptTuple;
        if (info.IsSuicide || !killer.Is(CustomRoleTypes.Impostor) || !Block(killer, target, killer)) return true;
        info.CanKill = false;
        killer.SetKillCooldown();
        return false;
    }
}
