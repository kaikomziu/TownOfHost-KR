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

namespace TownOfHost.Roles.Impostor;

/// <summary>[TOH-KR] サイドキラー。能力ボタンで近くの人をマッドキラーにする。自分が死ぬとその人が昇格する。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SideKiller : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SideKiller),
            player => new SideKiller(player),
            CustomRoles.SideKiller,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            69700,
            SetupOptionItem,
            "sdk"
        );
    public SideKiller(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte childId = byte.MaxValue;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("SideKillerButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var target = childId == byte.MaxValue ? SnrTools.Nearest(Player, 1.8f, SnrTools.CanConvert) : null;
        if (target == null) { ResetCooldown = false; return; }
        childId = target.PlayerId;
        SnrTools.Convert(target, CustomRoles.MadKiller);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || childId == byte.MaxValue || player.IsAlive() || GameStates.IsMeeting) return;
        if (Utils.GetPlayerById(childId)?.GetRoleClass() is Madmate.MadKiller child) child.Promote();
    }
}
