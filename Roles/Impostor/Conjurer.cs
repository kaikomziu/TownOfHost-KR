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

/// <summary>[TOH-KR] 魔術師。能力ボタンでビーコンを 3 か所に置き、次に押すと三角形の中の人を全員倒す。普通のキルはできない。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Conjurer : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Conjurer),
            player => new Conjurer(player),
            CustomRoles.Conjurer,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            71200,
            SetupOptionItem,
            "cjr"
        );
    public Conjurer(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly List<Vector2> beacons = new();

    public bool CanUseKillButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("ConjurerButton");
    private static float Side(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    private bool Inside(Vector2 p)
    {
        float d1 = Side(p, beacons[0], beacons[1]), d2 = Side(p, beacons[1], beacons[2]), d3 = Side(p, beacons[2], beacons[0]);
        return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (beacons.Count < 3) beacons.Add(Player.GetTruePosition());
        else
        {
            foreach (var target in Main.AllAlivePlayerControls.Where(p => !p.inVent && !p.Is(CustomRoleTypes.Impostor) && Inside(p.GetTruePosition())).ToArray())
                SnrTools.Kill(Player, target, CustomDeathReason.Spell);
            beacons.Clear();
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false) => Utils.ColorString(Palette.ImpostorRed, $"({beacons.Count}/3)");
}
