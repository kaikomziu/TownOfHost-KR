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
/// [TOH-KR] バルーナー。ファントムのボタンで爆発して周りの人を倒す。歩くほど爆発の範囲が広がる。
/// TownOfHost-Fun の仕様を参考に作り直した。
/// </summary>
public sealed class Ballooner : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Ballooner),
            player => new Ballooner(player),
            CustomRoles.Ballooner,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            45800,
            SetupOptionItem,
            "bln"
        );
    public Ballooner(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem MaxRadius;
    private static OptionItem WalkDistance;
    private enum OptionName { BalloonerMaxRadius, BalloonerWalkDistance }
    private const float Step = 0.25f;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        MaxRadius = FloatOptionItem.Create(RoleInfo, 11, OptionName.BalloonerMaxRadius, new(1f, 10f, 0.5f), 3f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        WalkDistance = FloatOptionItem.Create(RoleInfo, 12, OptionName.BalloonerWalkDistance, new(2f, 50f, 1f), 10f, false);
    }

    private float walked;
    private float radius;
    private Vector2 last;

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(radius);
    }
    public override void ReceiveRPC(MessageReader reader) => radius = reader.ReadSingle();

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active || !player.IsAlive()) return;
        var now = (Vector2)player.transform.position;
        var moved = Vector2.Distance(now, last);
        last = now;
        // ベントやテレポートで飛んだ分は数えない
        if (moved > 1f || player.inVent) return;
        walked += moved;
        if (walked < WalkDistance.GetFloat() || radius >= MaxRadius.GetFloat()) return;
        walked = 0f;
        radius = Mathf.Min(MaxRadius.GetFloat(), radius + Step);
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || radius <= 0f) return;
        ResetCooldown = true;
        var center = (Vector2)Player.transform.position;
        var victims = Main.AllAlivePlayerControls
            .Where(p => !p.Is(CustomRoleTypes.Impostor) && !p.Is(CustomRoles.GM) && !p.Is(CustomRoles.King)
                && Vector2.Distance(center, p.transform.position) <= radius)
            .ToArray();
        foreach (var victim in victims)
        {
            PlayerState.GetByPlayerId(victim.PlayerId).DeathReason = CustomDeathReason.Bombed;
            victim.SetRealKiller(Player);
            victim.RpcMurderPlayer(victim);
        }
        radius = 0f;
        walked = 0f;
        SendRPC();
        Utils.NotifyRoles();
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(radius > 0f ? Palette.ImpostorRed : Color.gray, $"({radius:0.##})");
    public override string GetAbilityButtonText() => GetString("BalloonerButton");
}
