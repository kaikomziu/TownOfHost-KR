using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ペリカン。キルボタンで相手を飲み込む。次の会議までペリカンが生きていれば、飲み込まれた人は死ぬ。
/// 先にペリカンが死ぬと吐き出される。役職の案は Goose Goose Duck の Pelican から(コードは新しく作ったもの)。
/// 飲み込まれた人はマップの外へ移し、視界と移動速度を 0 にしている。
/// </summary>
public sealed class Pelican : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Pelican),
            player => new Pelican(player),
            CustomRoles.Pelican,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            51300,
            SetupOptionItem,
            "pl",
            "#34c84b",
            true,
            countType: CountTypes.Pelican,
            assignInfo: new RoleAssignInfo(CustomRoles.Pelican, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(1, 1, 1)
            }
        );
    public Pelican(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False)
    {
        // ペリカンが死んでも抜けても吐き出せるように、全員の更新で見る
        CustomRoleManager.OnFixedUpdateOthers.Add(CheckRelease);
    }

    private static OptionItem OptionCooldown;
    private static OptionItem OptionCanVent;
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 11, GeneralOption.CanVent, true, false);
    }

    private static readonly Vector2 Belly = new(120f, 120f);
    /// <summary>飲み込まれている人 → (飲み込んだペリカン, 元の移動速度)</summary>
    private static readonly Dictionary<byte, (byte pelican, float speed)> swallowed = new();

    [GameModuleInitializer]
    public static void Init() => swallowed.Clear();
    public static bool IsSwallowed(byte id) => swallowed.ContainsKey(id);

    public float CalculateKillCooldown() => OptionCooldown.GetFloat();
    public bool CanUseSabotageButton() => false;
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(true);

    /// <summary>飲み込まれた人の視界を消す</summary>
    public static void ApplySwallowedOptions(PlayerControl player, IGameOptions opt)
    {
        if (!IsSwallowed(player.PlayerId)) return;
        opt.SetFloat(FloatOptionNames.CrewLightMod, 0f);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, 0f);
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (info.IsSuicide) return;
        info.DoKill = false;
        var target = info.AttemptTarget;
        if (!info.CanKill || IsSwallowed(target.PlayerId)) return;

        swallowed[target.PlayerId] = (Player.PlayerId, Main.AllPlayerSpeed[target.PlayerId]);
        Main.AllPlayerSpeed[target.PlayerId] = Main.MinSpeed;
        target.RpcSnapToForced(Belly);
        SendRPC(target.PlayerId, true);
        Logger.Info($"{Player.GetNameWithRole()} が {target.GetNameWithRole()} を飲み込んだ", "Pelican");
        Player.SetKillCooldown();
        Utils.SyncAllSettings();
        Utils.NotifyRoles();
    }
    /// <summary>飲み込んだペリカンがいなくなっていたら吐き出す</summary>
    private static void CheckRelease(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !swallowed.TryGetValue(player.PlayerId, out var info)) return;
        var pelican = Utils.GetPlayerById(info.pelican);
        if (pelican != null && pelican.IsAlive()) return;
        Release(player.PlayerId, info.pelican, info.speed, pelican);
        Utils.SyncAllSettings();
        Utils.NotifyRoles();
    }
    private static void Release(byte id, byte pelicanId, float speed, PlayerControl pelican)
    {
        swallowed.Remove(id);
        (CustomRoleManager.GetByPlayerId(pelicanId) as Pelican)?.SendRPC(id, false);
        Main.AllPlayerSpeed[id] = speed;
        // ペリカンが抜けてしまった時は、近くの位置が分からないので、その場に残して次の会議で戻す
        if (pelican != null) Utils.GetPlayerById(id)?.RpcSnapToForced(pelican.transform.position);
    }
    // 会議が開く時に、飲み込んでいる人が死ぬ
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (!Player.IsAlive()) return;
        foreach (var (id, (pelican, speed)) in swallowed.Where(x => x.Value.pelican == Player.PlayerId).ToArray())
        {
            swallowed.Remove(id);
            SendRPC(id, false);
            Main.AllPlayerSpeed[id] = speed;
            var victim = Utils.GetPlayerById(id);
            if (victim == null || !victim.IsAlive()) continue;
            var state = PlayerState.GetByPlayerId(id);
            state.DeathReason = CustomDeathReason.Kill;
            victim.SetRealKiller(Player);
            victim.RpcExileV2();
            state.SetDead();
        }
        Utils.CountAlivePlayers(true);
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen)) return "";
        var count = swallowed.Count(x => x.Value.pelican == Player.PlayerId);
        return count == 0 ? "" : Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("PelicanCount"), count));
    }
    public bool OverrideKillButtonText(out string text)
    {
        text = GetString("PelicanButton");
        return true;
    }

    private void SendRPC(byte id, bool isSwallowed)
    {
        using var sender = CreateSender();
        sender.Writer.Write(id);
        sender.Writer.Write(isSwallowed);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var id = reader.ReadByte();
        if (reader.ReadBoolean()) swallowed[id] = (Player.PlayerId, 1f);
        else swallowed.Remove(id);
    }
}
