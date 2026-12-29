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

/// <summary>[TOH-KR] 忍者。キルボタン 1 回で相手に印を付け(2 回でキル)、能力ボタンで印の相手の場所へ飛んで倒す。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Ninja : RoleBase, IImpostor, IUsePhantomButton, IDoubleTrigger
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Ninja),
            player => new Ninja(player),
            CustomRoles.Ninja,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            68000,
            SetupOptionItem,
            "nja"
        );
    public Ninja(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte markedId = byte.MaxValue;
    private bool jumping;

    public override void Add() => Player.AddDoubleTrigger();
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("NinjaButton");
    public bool NeedsDoubleTrigger(PlayerControl target) => !jumping && markedId != target.PlayerId;
    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        markedId = target.PlayerId;
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;
    public override void OnStartMeeting() => markedId = byte.MaxValue;
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        var target = markedId == byte.MaxValue ? null : Utils.GetPlayerById(markedId);
        if (target == null || !target.IsAlive() || target.inVent || Roles.Neutral.Pelican.IsSwallowed(markedId)) { ResetCooldown = false; return; }
        markedId = byte.MaxValue;
        Player.RpcSnapToForced(target.transform.position);
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !Player.IsAlive() || !target.IsAlive()) return;
            // 飛んでのキルは、印を付ける操作にしない
            jumping = true;
            CustomRoleManager.OnCheckMurder(Player, target, Player, target);
            jumping = false;
        }, 0.3f, "Ninja");
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == markedId ? Utils.ColorString(Palette.ImpostorRed, "◎") : "";
    }
}
