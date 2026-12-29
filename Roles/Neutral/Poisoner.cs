using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] 毒使い。キルが少し遅れて効く。最後の殺人者になると勝利。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Poisoner : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Poisoner),
            player => new Poisoner(player),
            CustomRoles.Poisoner,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            64000,
            SetupOptionItem,
            "poi30",
            "#478760",
            true,
            countType: CountTypes.Poisoner
        );
    public Poisoner(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem KillCooldown;
    private static OptionItem CanVent;
    private static OptionItem ImpostorVision;
    private static OptionItem Delay;
    private enum OptionName { PoisonerDelay }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, true, false);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.ImpostorVision, true, false);
        Delay = FloatOptionItem.Create(RoleInfo, 11, OptionName.PoisonerDelay, new(1f, 30f, 1f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public bool CanUseKillButton() => Player.IsAlive();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());
    private readonly Dictionary<byte, float> poisoned = new();
    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        info.DoKill = false;
        if (poisoned.TryAdd(info.AttemptTarget.PlayerId, Delay.GetFloat())) info.AttemptKiller.SetKillCooldown();
    }
    private void Kill(byte id)
    {
        poisoned.Remove(id);
        var target = Utils.GetPlayerById(id);
        if (target == null || !target.IsAlive()) return;
        PlayerState.GetByPlayerId(id).DeathReason = CustomDeathReason.Kill;
        target.SetRealKiller(Player);
        target.RpcMurderPlayer(target);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || poisoned.Count == 0 || !GameStates.IsInTask) return;
        foreach (var id in poisoned.Keys.ToArray())
        {
            poisoned[id] -= Time.fixedDeltaTime;
            if (poisoned[id] <= 0f) Kill(id);
        }
    }
    // 会議が始まる前に毒が回りきる
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        foreach (var id in poisoned.Keys.ToArray()) Kill(id);
    }
}
