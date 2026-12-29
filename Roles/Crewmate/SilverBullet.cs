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

/// <summary>[TOH-KR] シルバーバレット。ベントのそばでペットを撫でると、前のターンにそのベントを使った人がわかる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class SilverBullet : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SilverBullet),
            player => new SilverBullet(player),
            CustomRoles.SilverBullet,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            68900,
            SetupOptionItem,
            "slb",
            "#b7b7b7"
        );
    public SilverBullet(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private Dictionary<int, HashSet<byte>> current = new(), previous = new();
    protected override float CooldownSeconds => Cooldown.GetFloat();
    public static void OnVent(PlayerControl user, int ventId)
    {
        foreach (var bullet in CustomRoleManager.AllActiveRoles.Values.OfType<SilverBullet>())
        {
            if (!bullet.current.TryGetValue(ventId, out var users)) bullet.current[ventId] = users = new();
            users.Add(user.PlayerId);
        }
    }
    public override void OnStartMeeting() { previous = current; current = new(); }
    protected override bool UseAbility()
    {
        var pos = Player.GetTruePosition();
        var vent = ShipStatus.Instance.AllVents.FirstOrDefault(v => Vector2.Distance(pos, v.transform.position) < 1.2f);
        if (vent == null) return false;
        var names = previous.TryGetValue(vent.Id, out var users) ? string.Join(", ", users.Select(RoleTools.Name)) : GetString("SilverBulletNone");
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString("SilverBulletResult"), names));
        return true;
    }
}
