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

/// <summary>[TOH-KR] サンタ。キルボタンでクルーに役職をプレゼントする。クルーでない相手に渡すと自分が死ぬ。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Santa : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Santa),
            player => new Santa(player),
            CustomRoles.Santa,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            69000,
            SetupOptionItem,
            "snt",
            "#e06666",
            true
        );
    public Santa(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Uses;
    private enum OptionName { SantaUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.SantaUses, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;
    private static readonly CustomRoles[] Presents = { CustomRoles.Mayor, CustomRoles.Lighter, CustomRoles.Bait, CustomRoles.SeeingOff, CustomRoles.Dictator, CustomRoles.Trapper, CustomRoles.Star, CustomRoles.SpeedBooster };

    public bool CanUseKillButton() => Player.IsAlive() && remaining > 0;
    public bool IsKiller => false;
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        var (me, target) = info.AttemptTuple;
        info.DoKill = false;
        if (remaining <= 0) return;
        remaining--;
        if (!target.Is(CustomRoleTypes.Crewmate) || !SnrTools.CanConvert(target))
        {
            PlayerState.GetByPlayerId(me.PlayerId).DeathReason = CustomDeathReason.Misfire;
            me.RpcMurderPlayer(me);
            return;
        }
        var list = Presents.Where(r => r.GetRoleInfo()?.BaseRoleType() == RoleTypes.Crewmate && !target.Is(r)).ToArray();
        if (list.Length > 0) SnrTools.Convert(target, list[IRandom.Instance.Next(list.Length)]);
        me.SetKillCooldown();
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");
}
