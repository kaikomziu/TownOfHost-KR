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

/// <summary>[TOH-KR] マトリョーシカ。死体のそばでペットを撫でると、その人の見た目をしばらく着る。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Matryoshka : PetAbilityRole, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Matryoshka),
            player => new Matryoshka(player),
            CustomRoles.Matryoshka,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            70400,
            SetupOptionItem,
            "mtr"
        );
    public Matryoshka(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Duration;
    private enum OptionName { DisguiseDuration }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Duration = FloatOptionItem.Create(RoleInfo, 11, OptionName.DisguiseDuration, new(5f, 60f, 5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    private int disguise;
    private void Wear(NetworkedPlayerInfo.PlayerOutfit outfit)
    {
        SnrTools.Disguise(Player, outfit);
        var current = ++disguise;
        _ = new LateTask(() => { if (current == disguise) Undress(); }, Duration.GetFloat(), "Disguise");
    }
    private void Undress()
    {
        disguise++;
        if (Camouflage.PlayerSkins.TryGetValue(Player.PlayerId, out var mine)) SnrTools.Disguise(Player, mine);
    }
    public override void OnStartMeeting() => Undress();
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        var pos = Player.GetTruePosition();
        var body = Object.FindObjectsOfType<DeadBody>().FirstOrDefault(b => Vector2.Distance(pos, b.TruePosition) < 1.5f);
        if (body == null || !Camouflage.PlayerSkins.TryGetValue(body.ParentId, out var outfit)) return false;
        Wear(outfit);
        return true;
    }
}
