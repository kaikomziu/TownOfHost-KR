using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ゾンビ。キルクールは短いが足が遅く、キルするほど遅くなる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Zombie : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Zombie),
            player => new Zombie(player),
            CustomRoles.Zombie,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            63500,
            SetupOptionItem,
            "zom25"
        );
    public Zombie(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    private int kills;
    private bool slowed;
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || slowed || StartReveal.Active || !GameStates.IsInTask) return;
        slowed = true;
        SpeedEffect.Slow(Player, Main.AllPlayerSpeed[Player.PlayerId] * 0.3f);
    }
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        kills++;
        SpeedEffect.Slow(Player, 0.1f);
    }
}
