using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] グリーディ。キルするたびに、キルクールが短い値と長い値で入れ替わる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Greedy : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Greedy),
            player => new Greedy(player),
            CustomRoles.Greedy,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            62500,
            SetupOptionItem,
            "gre15"
        );
    public Greedy(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem OddCooldown;
    private static OptionItem EvenCooldown;
    private enum OptionName { GreedyOdd, GreedyEven }
    private static void SetupOptionItem()
    {
        OddCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.GreedyOdd, new(2.5f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
        EvenCooldown = FloatOptionItem.Create(RoleInfo, 11, OptionName.GreedyEven, new(2.5f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private int kills;
    public float CalculateKillCooldown() => kills % 2 == 1 ? OddCooldown.GetFloat() : EvenCooldown.GetFloat();
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        kills++;
        Player.ResetKillCooldown();
        Player.SyncSettings();
        _ = new LateTask(() => Player.SetKillCooldown(), 0.2f, "RefreshCooldown");
    }
}
