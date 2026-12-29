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

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 式神。陰陽師が作る。陰陽師が勝てば一緒に勝つ。ペットを撫でると陰陽師の見た目になる。陰陽師が死ぬと一緒に死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class ShermansServant : PetAbilityRole, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ShermansServant),
            player => new ShermansServant(player),
            CustomRoles.ShermansServant,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            72100,
            SetupOptionItem,
            "sms",
            "#7d6bd1",
            countType: CountTypes.None,
            assignInfo: new RoleAssignInfo(CustomRoles.ShermansServant, CustomRoleTypes.Neutral) { IsInitiallyAssignableCallBack = () => false }
        );
    public ShermansServant(PlayerControl player) : base(RoleInfo, player)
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
    private static PlayerControl Shaman => Main.AllAlivePlayerControls.FirstOrDefault(p => p.Is(CustomRoles.OrientalShaman));
    protected override bool UseAbility()
    {
        var shaman = Shaman;
        if (shaman == null || !Camouflage.PlayerSkins.TryGetValue(shaman.PlayerId, out var outfit)) return false;
        Wear(outfit);
        return true;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !player.IsAlive() || Shaman != null) return;
        SnrTools.Kill(player, player, CustomDeathReason.Suicide);
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.Is(CustomRoles.OrientalShaman) ? Utils.ColorString(RoleInfo.RoleColor, "♦") : "";
    }
}
