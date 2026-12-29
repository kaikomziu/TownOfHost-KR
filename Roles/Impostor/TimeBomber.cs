using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using System.Collections.Generic;
using System.Linq;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 時限爆弾魔。キルの代わりに爆弾を付ける。時間が経つと爆発する。会議が始まるか、本人が死ぬと爆弾は消える。
/// TownOfHost_L の仕様を参考に作り直した。
/// </summary>
public sealed class TimeBomber : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TimeBomber),
            player => new TimeBomber(player),
            CustomRoles.TimeBomber,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            44900,
            SetupOptionItem,
            "tbm"
        );
    public TimeBomber(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static OptionItem Fuse;
    private static OptionItem Radius;
    private enum OptionName { TimeBomberFuse, TimeBomberRadius }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Fuse = FloatOptionItem.Create(RoleInfo, 11, OptionName.TimeBomberFuse, new(3f, 60f, 1f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Radius = FloatOptionItem.Create(RoleInfo, 12, OptionName.TimeBomberRadius, new(0f, 5f, 0.5f), 0f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    /// <summary>爆弾の付いた人と残り秒(ホストだけが持つ)</summary>
    private readonly Dictionary<byte, float> bombs = new();

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!info.CanKill || info.IsSuicide) return;
        var (killer, target) = info.AttemptTuple;
        info.DoKill = false;
        if (!bombs.TryAdd(target.PlayerId, Fuse.GetFloat())) return;
        Logger.Info($"{killer.GetNameWithRole()} が {target.GetNameWithRole()} に爆弾を付けた", "TimeBomber");
        killer.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnFixedUpdate(PlayerControl _)
    {
        if (!AmongUsClient.Instance.AmHost || bombs.Count == 0 || StartReveal.Active) return;
        if (!Player.IsAlive())
        {
            bombs.Clear();
            return;
        }
        foreach (var id in bombs.Keys.ToArray())
        {
            bombs[id] -= Time.fixedDeltaTime;
            if (bombs[id] > 0f) continue;
            bombs.Remove(id);
            Explode(Utils.GetPlayerById(id));
        }
    }
    private void Explode(PlayerControl target)
    {
        if (target == null || !target.IsAlive()) return;
        var center = (Vector2)target.transform.position;
        var radius = Radius.GetFloat();
        var victims = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId == target.PlayerId
                || (radius > 0f && p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM) && !p.Is(CustomRoles.King) && Vector2.Distance(center, p.transform.position) <= radius))
            .ToArray();
        foreach (var victim in victims)
        {
            PlayerState.GetByPlayerId(victim.PlayerId).DeathReason = CustomDeathReason.Bombed;
            victim.SetRealKiller(Player);
            victim.RpcMurderPlayer(victim);
        }
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => bombs.Clear();
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && bombs.ContainsKey(seen.PlayerId) ? Utils.ColorString(Palette.ImpostorRed, "●") : "";
    }
}
