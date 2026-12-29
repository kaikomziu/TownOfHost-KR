using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] ノーティファー。キルクールは短いが、キルすると時々全員の画面が光る。TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Notifier : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Notifier),
            player => new Notifier(player),
            CustomRoles.Notifier,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            45700,
            SetupOptionItem,
            "ntf"
        );
    public Notifier(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static OptionItem Chance;
    private enum OptionName { NotifierChance }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Chance = IntegerOptionItem.Create(RoleInfo, 11, OptionName.NotifierChance, new(0, 100, 5), 50, false)
            .SetValueFormat(OptionFormat.Percent);
    }

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        if (IRandom.Instance.Next(100) >= Chance.GetInt()) return;
        foreach (var p in Main.AllAlivePlayerControls) p.KillFlash();
    }
}
