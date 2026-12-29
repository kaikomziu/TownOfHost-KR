using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Patches;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] マガジナー。能力ボタンで弾を補充(キルクールは最初から)、ペットを撫でると弾を使ってすぐキルできる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Magaziner : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Magaziner),
            player => new Magaziner(player),
            CustomRoles.Magaziner,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            70500,
            SetupOptionItem,
            "mgz"
        );
    public Magaziner(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Short;
    private static OptionItem Max;
    private enum OptionName { MagazinerShort, MagazinerMax }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Short = FloatOptionItem.Create(RoleInfo, 11, OptionName.MagazinerShort, new(2.5f, 30f, 2.5f), 2.5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Max = IntegerOptionItem.Create(RoleInfo, 12, OptionName.MagazinerMax, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Pieces);
    }

    private int ammo;

    public override void Add() => PetActionManager.Register(Player.PlayerId, Consume);
    public override void OnDestroy() => PetActionManager.Unregister(Player.PlayerId);
    private void Consume()
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || ammo <= 0) return;
        ammo--;
        Player.SetKillCooldown(Short.GetFloat());
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("MagazinerButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (ammo >= Max.GetInt()) { ResetCooldown = false; return; }
        ammo++;
        Player.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false) => Utils.ColorString(Color.yellow, $"({ammo}/{Max.GetInt()})");
}
