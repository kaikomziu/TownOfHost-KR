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

/// <summary>[TOH-KR] バンシー。能力ボタンで近くの人に妖精を付け、もう一度押すと妖精が付いている人が死ぬ。妖精はすれ違った人に移る。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Banshee : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Banshee),
            player => new Banshee(player),
            CustomRoles.Banshee,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            71100,
            SetupOptionItem,
            "bns"
        );
    public Banshee(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte hostId = byte.MaxValue;
    private float moveAt;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("BansheeButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (hostId == byte.MaxValue)
        {
            var near = SnrTools.Nearest(Player, 1.8f, p => !p.Is(CustomRoleTypes.Impostor));
            if (near == null) { ResetCooldown = false; return; }
            hostId = near.PlayerId;
            moveAt = Time.time + 3f;
        }
        else
        {
            var target = Utils.GetPlayerById(hostId);
            hostId = byte.MaxValue;
            if (target != null && target.IsAlive()) SnrTools.Kill(Player, target, CustomDeathReason.Spell);
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnStartMeeting() => hostId = byte.MaxValue;
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || hostId == byte.MaxValue || Time.time < moveAt) return;
        var holder = Utils.GetPlayerById(hostId);
        if (holder == null || !holder.IsAlive()) { hostId = byte.MaxValue; return; }
        var next = SnrTools.Nearest(holder, 0.8f, p => !p.Is(CustomRoleTypes.Impostor));
        if (next == null) return;
        hostId = next.PlayerId;
        moveAt = Time.time + 3f;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == hostId ? Utils.ColorString(RoleInfo.RoleColor, "✿") : "";
    }
}
