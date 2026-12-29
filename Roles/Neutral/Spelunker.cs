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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] スペランカー。ベントの上・はしご・移動床で時々死ぬ。最後まで生き残ると勝利を横取りする。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Spelunker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Spelunker),
            player => new Spelunker(player),
            CustomRoles.Spelunker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            66700,
            SetupOptionItem,
            "spl",
            "#d9a441"
        );
    public Spelunker(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Chance;
    private static OptionItem SabotageTime;
    private enum OptionName { SpelunkerChance, SpelunkerSabotageTime }
    private static void SetupOptionItem()
    {
        Chance = IntegerOptionItem.Create(RoleInfo, 10, OptionName.SpelunkerChance, new(0, 100, 5), 20, false)
            .SetValueFormat(OptionFormat.Percent);
        SabotageTime = FloatOptionItem.Create(RoleInfo, 11, OptionName.SpelunkerSabotageTime, new(5f, 90f, 5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private bool onLadder, onPlatform, onVent;
    private float sabotage, grace = 5f;

    public bool CanSteal() => Player.IsAlive();
    public override void AfterMeetingTasks() { grace = 5f; sabotage = 0f; }

    private void Fall(float delay)
    {
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !Player.IsAlive()) return;
            PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Fall;
            Player.RpcMurderPlayer(Player);
        }, delay, "Spelunker");
    }
    private void Try(float delay = 0f)
    {
        if (IRandom.Instance.Next(100) < Chance.GetInt()) Fall(delay);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active || !player.IsAlive()) return;
        var ladder = player.MyPhysics.Animations.IsPlayingAnyLadderAnimation();
        var platform = player.inMovingPlat;
        Vector2 me = player.GetTruePosition();
        var vent = ShipStatus.Instance.AllVents.Any(v => Vector2.Distance(me, v.transform.position) < 0.35f);
        // 始まった直後と会議の直後は見逃す
        if (grace > 0f) grace -= Time.fixedDeltaTime;
        else
        {
            if (ladder && !onLadder) Try(2.5f);
            if (platform && !onPlatform) Try(3f);
            if (vent && !onVent) Try();
        }
        onLadder = ladder;
        onPlatform = platform;
        onVent = vent;

        var critical = Utils.IsActive(SystemTypes.Reactor) || Utils.IsActive(SystemTypes.Laboratory)
            || Utils.IsActive(SystemTypes.LifeSupp) || Utils.IsActive(SystemTypes.HeliSabotage);
        sabotage = critical ? sabotage + Time.fixedDeltaTime : 0f;
        if (sabotage >= SabotageTime.GetFloat()) { sabotage = 0f; Fall(0f); }
    }
}
