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

/// <summary>[TOH-KR] ドッペルゲンガー。変身した相手を倒すとキルクールが短くなり、それ以外だと長くなる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Doppelganger : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Doppelganger),
            player => new Doppelganger(player),
            CustomRoles.Doppelganger,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            70000,
            SetupOptionItem,
            "dpg"
        );
    public Doppelganger(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Short;
    private static OptionItem Long;
    private enum OptionName { DoppelgangerShort, DoppelgangerLong }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Short = FloatOptionItem.Create(RoleInfo, 11, OptionName.DoppelgangerShort, new(2.5f, 60f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Long = FloatOptionItem.Create(RoleInfo, 12, OptionName.DoppelgangerLong, new(10f, 120f, 2.5f), 50f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte shapeId = byte.MaxValue;
    private float current = 30f;

    public float CalculateKillCooldown() => current;
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();
        AURoleOptions.ShapeshifterDuration = 30f;
    }
    public override void OnShapeshift(PlayerControl target) => shapeId = Is(target) ? byte.MaxValue : target.PlayerId;
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        current = info.AttemptTarget.PlayerId == shapeId ? Short.GetFloat() : Long.GetFloat();
        Main.AllPlayerKillCooldown[Player.PlayerId] = current;
        Player.MarkDirtySettings();
    }
}
