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

/// <summary>[TOH-KR] ルーラー。能力ボタンで近くのクルーをマッドメイトに変える。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Ruler : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Ruler),
            player => new Ruler(player),
            CustomRoles.Ruler,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            69800,
            SetupOptionItem,
            "rlr"
        );
    public Ruler(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private bool used;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("RulerButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var target = used ? null : SnrTools.Nearest(Player, 1.8f, p => p.Is(CustomRoleTypes.Crewmate) && SnrTools.CanConvert(p));
        if (target == null) { ResetCooldown = false; return; }
        used = true;
        SnrTools.Convert(target, CustomRoles.Madmate);
    }
}
