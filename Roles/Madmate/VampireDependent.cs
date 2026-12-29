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
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] 眷属。ヴァンパイアが作る。ペットを撫でてキルでき、停電中は視界が広い。ヴァンパイアが全員死ぬと一緒に死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class VampireDependent : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(VampireDependent),
            player => new VampireDependent(player),
            CustomRoles.VampireDependent,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Madmate,
            72000,
            SetupOptionItem,
            "vdp",
            assignInfo: new RoleAssignInfo(CustomRoles.VampireDependent, CustomRoleTypes.Madmate) { IsInitiallyAssignableCallBack = () => false }
        );
    public VampireDependent(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    protected override float CooldownSeconds => Cooldown.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        var rate = Utils.IsActive(SystemTypes.Electrical) ? 5f : 0.5f;
        opt.SetFloat(FloatOptionNames.CrewLightMod, opt.GetFloat(FloatOptionNames.CrewLightMod) * rate);
    }
    protected override bool UseAbility()
    {
        var target = SnrTools.Nearest(Player, 1.5f, p => !p.Is(CustomRoleTypes.Impostor));
        return target != null && CustomRoleManager.OnCheckMurder(Player, target);
    }
    private bool wasDark;
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive()) return;
        var dark = Utils.IsActive(SystemTypes.Electrical);
        if (dark != wasDark) { wasDark = dark; player.MarkDirtySettings(); }
        if (Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoles.Vampire))) return;
        SnrTools.Kill(player, player, CustomDeathReason.Suicide);
    }
}
