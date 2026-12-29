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

/// <summary>[TOH-KR] ロケット。キルボタンで人を掴んで運び、能力ボタンでまとめて空へ打ち上げる(死体は残らない)。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class Rocket : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Rocket),
            player => new Rocket(player),
            CustomRoles.Rocket,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            70800,
            SetupOptionItem,
            "rck"
        );
    public Rocket(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 15f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private readonly HashSet<byte> grabbed = new();
    private float wait;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("RocketButton");
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        grabbed.Add(target.PlayerId);
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || Player.inVent) return;
        ResetCooldown = true;
        if (grabbed.Count == 0) { ResetCooldown = false; return; }
        foreach (var id in grabbed)
        {
            var target = Utils.GetPlayerById(id);
            if (target != null && target.IsAlive()) SnrTools.Vanish(Player, target, CustomDeathReason.Bombed);
        }
        grabbed.Clear();
    }
    public override void OnStartMeeting() => grabbed.Clear();
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || grabbed.Count == 0) return;
        if (!player.IsAlive()) { grabbed.Clear(); return; }
        wait -= Time.fixedDeltaTime;
        if (wait > 0f || player.inVent) return;
        wait = 0.2f;
        foreach (var id in grabbed)
        {
            var target = Utils.GetPlayerById(id);
            if (RoleTools.CanMove(target)) target.RpcSnapToForced(player.transform.position, SendOption.None);
        }
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && grabbed.Contains(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "◎") : "";
    }
}
