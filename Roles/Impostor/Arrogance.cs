using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] アロガンス。キルするたびにキルクールが縮む。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Arrogance : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Arrogance),
            player => new Arrogance(player),
            CustomRoles.Arrogance,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            62600,
            SetupOptionItem,
            "arr16"
        );
    public Arrogance(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem KillCooldown;
    private static OptionItem Reduce;
    private enum OptionName { ArroganceReduce }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Reduce = FloatOptionItem.Create(RoleInfo, 11, OptionName.ArroganceReduce, new(2.5f, 30f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private int kills;
    public float CalculateKillCooldown() => Mathf.Max(5f, KillCooldown.GetFloat() - Reduce.GetFloat() * kills);
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        kills++;
        Player.ResetKillCooldown();
        Player.SyncSettings();
        _ = new LateTask(() => Player.SetKillCooldown(), 0.2f, "RefreshCooldown");
    }
}
