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
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Neutral;

/// <summary>[TOH-KR] 悪女。キルボタンで最初に選んだ人が本命、次からはキープ。本命と 2 人とも生き残ると勝利を横取りする。 TheOtherRoles(-GM) の仕様を参考に作り直した。</summary>
public sealed class Akujo : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Akujo),
            player => new Akujo(player),
            CustomRoles.Akujo,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            68300,
            SetupOptionItem,
            "akj",
            "#e839b9",
            true
        );
    public Akujo(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Keeps;
    private static OptionItem Limit;
    private enum OptionName { AkujoKeeps, AkujoLimit }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Keeps = IntegerOptionItem.Create(RoleInfo, 11, OptionName.AkujoKeeps, new(0, 5, 1), 2, false)
            .SetValueFormat(OptionFormat.Players);
        Limit = FloatOptionItem.Create(RoleInfo, 12, OptionName.AkujoLimit, new(30f, 300f, 30f), 90f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte honmeiId = byte.MaxValue;
    private readonly HashSet<byte> keeps = new();
    private float elapsed;
    private bool Chosen => honmeiId != byte.MaxValue;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(honmeiId);
        sender.Writer.Write(string.Join(",", keeps));
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        honmeiId = reader.ReadByte();
        keeps.Clear();
        foreach (var s in reader.ReadString().Split(','))
            if (byte.TryParse(s, out var id)) keeps.Add(id);
    }

    public bool CanUseKillButton() => Player.IsAlive() && (!Chosen || keeps.Count < Keeps.GetInt());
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
        if (!CanUseKillButton() || target.PlayerId == honmeiId || keeps.Contains(target.PlayerId)) return;
        if (!Chosen)
        {
            honmeiId = target.PlayerId;
            RoleTools.Tell(target, RoleTools.Title(RoleInfo), string.Format(GetString("AkujoHonmei"), RoleTools.Name(Player.PlayerId)));
        }
        else
        {
            keeps.Add(target.PlayerId);
            RoleTools.Tell(target, RoleTools.Title(RoleInfo), string.Format(GetString("AkujoKeep"), RoleTools.Name(Player.PlayerId)));
        }
        SendRPC();
        me.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    private void Die(PlayerControl pc)
    {
        PlayerState.GetByPlayerId(pc.PlayerId).DeathReason = CustomDeathReason.FollowingSuicide;
        pc.RpcMurderPlayer(pc);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active) return;
        var honmei = Chosen ? Utils.GetPlayerById(honmeiId) : null;
        if (!Chosen)
        {
            // 時間内に本命を選べないと死ぬ
            if (!player.IsAlive()) return;
            elapsed += Time.fixedDeltaTime;
            if (elapsed >= Limit.GetFloat()) Die(player);
            return;
        }
        // 本命とは一蓮托生
        if (player.IsAlive() && honmei != null && !honmei.IsAlive()) Die(player);
        else if (!player.IsAlive() && honmei != null && honmei.IsAlive()) Die(honmei);
    }
    public bool CanSteal() => Player.IsAlive() && Chosen && Utils.GetPlayerById(honmeiId)?.IsAlive() == true;
    public byte HonmeiId => honmeiId;
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!Is(seer)) return "";
        if (seen.PlayerId == honmeiId) return Utils.ColorString(RoleInfo.RoleColor, "♥");
        return keeps.Contains(seen.PlayerId) ? Utils.ColorString(RoleInfo.RoleColor, "♡") : "";
    }
}
