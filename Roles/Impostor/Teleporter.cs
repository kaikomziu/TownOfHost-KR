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

/// <summary>[TOH-KR] テレポーター。能力ボタンで、生きている全員を誰か 1 人の場所に集める。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Teleporter : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Teleporter),
            player => new Teleporter(player),
            CustomRoles.Teleporter,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            66000,
            SetupOptionItem,
            "tlp"
        );
    public Teleporter(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 40f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("TeleporterButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var movable = Main.AllAlivePlayerControls
            .Where(p => RoleTools.CanMove(p) && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId)).ToArray();
        if (movable.Length < 2) { ResetCooldown = false; return; }
        Vector2 to = movable[IRandom.Instance.Next(movable.Length)].transform.position;
        foreach (var pc in movable) pc.RpcSnapToForced(to);
    }
}
