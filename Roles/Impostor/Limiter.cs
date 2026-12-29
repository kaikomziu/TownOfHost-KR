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
/// [TOH-KR] リミッター。キルクールは短いが、会議の回数・経過時間・キル数のどれかが限界に達すると自爆モードになる。
/// 自爆モードでキルしようとすると周りを巻き込んで爆発し、会議が開くと会議のあとに 1 人で爆発する。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Limiter : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Limiter),
            player => new Limiter(player),
            CustomRoles.Limiter,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            45600,
            SetupOptionItem,
            "lim"
        );
    public Limiter(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem KillCooldown;
    private static OptionItem MeetingLimit;
    private static OptionItem TimeLimit;
    private static OptionItem KillLimit;
    private static OptionItem Radius;
    private enum OptionName { LimiterMeetingLimit, LimiterTimeLimit, LimiterKillLimit, LimiterRadius }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        MeetingLimit = IntegerOptionItem.Create(RoleInfo, 11, OptionName.LimiterMeetingLimit, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        TimeLimit = FloatOptionItem.Create(RoleInfo, 12, OptionName.LimiterTimeLimit, new(30f, 600f, 30f), 180f, false)
            .SetValueFormat(OptionFormat.Seconds);
        KillLimit = IntegerOptionItem.Create(RoleInfo, 13, OptionName.LimiterKillLimit, new(1, 15, 1), 4, false)
            .SetValueFormat(OptionFormat.Times);
        Radius = FloatOptionItem.Create(RoleInfo, 14, OptionName.LimiterRadius, new(0.5f, 10f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Multiplier);
    }

    private bool limit;
    private bool explodeAfterMeeting;
    private int meetings;
    private int kills;
    private float elapsed;

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    private void Enter()
    {
        if (limit) return;
        limit = true;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(limit);
    }
    public override void ReceiveRPC(MessageReader reader) => limit = reader.ReadBoolean();

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!limit || !info.CanKill || info.IsSuicide) return;
        info.DoKill = false;
        var center = (Vector2)Player.transform.position;
        var victims = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM) && !p.Is(CustomRoles.King)
                && Vector2.Distance(center, p.transform.position) <= Radius.GetFloat())
            .ToArray();
        foreach (var victim in victims)
        {
            PlayerState.GetByPlayerId(victim.PlayerId).DeathReason = CustomDeathReason.Bombed;
            victim.SetRealKiller(Player);
            victim.RpcMurderPlayer(victim);
        }
        Explode();
    }
    private void Explode()
    {
        PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Bombed;
        Player.RpcMurderPlayer(Player);
    }
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        if (++kills >= KillLimit.GetInt()) Enter();
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || limit || StartReveal.Active || !player.IsAlive()) return;
        elapsed += Time.fixedDeltaTime;
        if (elapsed >= TimeLimit.GetFloat()) Enter();
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => explodeAfterMeeting = limit;
    public override void AfterMeetingTasks()
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive()) return;
        if (explodeAfterMeeting)
        {
            explodeAfterMeeting = false;
            Explode();
            return;
        }
        if (++meetings >= MeetingLimit.GetInt()) Enter();
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && Is(seen) && limit && Player.IsAlive() ? Utils.ColorString(Palette.ImpostorRed, "\n" + GetString("LimiterReady")) : "";
    }
}
