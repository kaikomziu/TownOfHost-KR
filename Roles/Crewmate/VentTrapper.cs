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

namespace TownOfHost.Roles.Crewmate;

/// <summary>[TOH-KR] ベントトラッパー。ベントのそばでペットを撫でて罠を仕掛けると、次に入った人がしばらく動けなくなる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class VentTrapper : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(VentTrapper),
            player => new VentTrapper(player),
            CustomRoles.VentTrapper,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            68800,
            SetupOptionItem,
            "vtr",
            "#b45f06"
        );
    public VentTrapper(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Stop;
    private enum OptionName { VentTrapperStop }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Stop = FloatOptionItem.Create(RoleInfo, 11, OptionName.VentTrapperStop, new(2.5f, 30f, 2.5f), 8f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<int> traps = new();
    private readonly HashSet<int> used = new();
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        var pos = Player.GetTruePosition();
        var vent = ShipStatus.Instance.AllVents.FirstOrDefault(v => Vector2.Distance(pos, v.transform.position) < 1.2f);
        if (vent == null || !used.Add(vent.Id)) return false;
        traps.Add(vent.Id);
        return true;
    }
    public static void OnVent(PlayerControl user, int ventId)
    {
        foreach (var trapper in CustomRoleManager.AllActiveRoles.Values.OfType<VentTrapper>().ToArray())
        {
            if (trapper.Is(user) || !trapper.traps.Remove(ventId)) continue;
            var seconds = Stop.GetFloat();
            _ = new LateTask(() =>
            {
                if (!user.IsAlive() || GameStates.IsMeeting) return;
                user.MyPhysics.RpcBootFromVent(ventId);
                SpeedEffect.AddFor(user, 0f, seconds);
            }, 0.6f, "VentTrapper");
        }
    }
}
