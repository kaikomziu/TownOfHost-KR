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

/// <summary>[TOH-KR] 自殺願望者。能力ボタンでいつでも自殺できるインポスター。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SuicideWisher : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SuicideWisher),
            player => new SuicideWisher(player),
            CustomRoles.SuicideWisher,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            66100,
            SetupOptionItem,
            "swr"
        );
    public SuicideWisher(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("SuicideWisherButton");
    private void KillBy(PlayerControl target, CustomDeathReason reason)
    {
        PlayerState.GetByPlayerId(target.PlayerId).DeathReason = reason;
        target.SetRealKiller(Player);
        target.RpcMurderPlayer(target);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        KillBy(Player, CustomDeathReason.Suicide);
    }
}
