using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] サボター。サボタージュ中だけキルできる。キルクールは短い。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Saboteur : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Saboteur),
            player => new Saboteur(player),
            CustomRoles.Saboteur,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            63100,
            SetupOptionItem,
            "sab21"
        );
    public Saboteur(PlayerControl player) : base(RoleInfo, player)
    { }
    private static OptionItem KillCooldown;
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        if (!(Utils.IsActive(SystemTypes.Reactor) || Utils.IsActive(SystemTypes.Electrical) || Utils.IsActive(SystemTypes.Laboratory) || Utils.IsActive(SystemTypes.Comms) || Utils.IsActive(SystemTypes.LifeSupp) || Utils.IsActive(SystemTypes.HeliSabotage))) info.DoKill = false;
    }
}
