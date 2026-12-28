using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;
using UnityEngine;

using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Modules;

// ファントムボタンを能力ボタンとして横取りする処理
// (TownOfHost-Pko のフォーク版 Town Of Host-P-P の RoleAbilityPatch / ActionButtonPatch から移植)
public static class PhantomButton
{
    /// <summary>前のキル(または会議)からの経過時間。キルクールの残りを計算するのに使う</summary>
    private static readonly Dictionary<byte, float> Elapsed = new();
    private static readonly HashSet<byte> HasKilled = new();

    [Attributes.GameModuleInitializer]
    public static void Init()
    {
        Elapsed.Clear();
        HasKilled.Clear();
    }

    public static void OnKill(PlayerControl killer)
    {
        Elapsed[killer.PlayerId] = 0f;
        HasKilled.Add(killer.PlayerId);
    }

    public static void Tick(PlayerControl player)
    {
        if (player.GetRoleClass() is not IUsePhantomButton) return;
        if (GameStates.IsMeeting) { Elapsed[player.PlayerId] = 0f; return; }
        if (!GameStates.IsInTask || player.inVent || !player.IsAlive()) return;
        Elapsed.TryGetValue(player.PlayerId, out var now);
        Elapsed[player.PlayerId] = now + Time.fixedDeltaTime;
    }

    private static float GetRemainingKillCooldown(PlayerControl player)
    {
        Elapsed.TryGetValue(player.PlayerId, out var elapsed);
        Main.AllPlayerKillCooldown.TryGetValue(player.PlayerId, out var killCooldown);
        // 開始直後の 10 秒キルクール
        if (MeetingStates.FirstMeeting && !Options.FixFirstKillCooldown.GetBool()
            && killCooldown > 10f && !HasKilled.Contains(player.PlayerId))
            killCooldown = 10f;
        var cooldown = killCooldown - elapsed;
        return cooldown <= 1f ? 0.005f : cooldown;
    }

    /// <summary>MOD 未導入の人がボタンを押したとき。処理したら true(本来の透明化はさせない)</summary>
    public static bool OnCheckVanish(PlayerControl player)
    {
        if (player.GetRoleClass() is not IUsePhantomButton role) return false;

        var adjustKillCooldown = true;
        bool? resetCooldown = true;
        role.OnClick(ref adjustKillCooldown, ref resetCooldown);
        var cooldown = GetRemainingKillCooldown(player);
        Logger.Info($"{player.GetNameWithRole()} が能力ボタンを使用", "PhantomButton");

        if (adjustKillCooldown)
        {
            Main.AllPlayerKillCooldown[player.PlayerId] = cooldown < 10 ? cooldown : cooldown * 2;
            player.SyncSettings();
        }

        // 本人の画面のボタンを「消えかけ」の状態から戻すため、役職を入れ直す
        var sender = CustomRpcSender.Create("PhantomButton", SendOption.None);
        sender.StartMessage(player.GetClientId());
        if (resetCooldown is not null)
        {
            sender.StartRpc(player.NetId, RpcCalls.SetRole)
                .Write((ushort)RoleTypes.Impostor)
                .Write(true)
                .EndRpc();
            if (role.IsPhantomRole)
            {
                sender.StartRpc(player.NetId, RpcCalls.SetRole)
                    .Write((ushort)RoleTypes.Phantom)
                    .Write(true)
                    .EndRpc();
            }
        }
        if (adjustKillCooldown && 10 < cooldown)
        {
            sender.StartRpc(player.NetId, RpcCalls.MurderPlayer)
                .WriteNetObject(player)
                .Write((int)MurderResultFlags.FailedProtected)
                .EndRpc();
        }
        if (resetCooldown is true && role.IsPhantomRole)
        {
            sender.StartRpc(player.NetId, RpcCalls.ProtectPlayer)
                .WriteNetObject(player)
                .Write(0)
                .EndRpc();
        }
        sender.EndMessage();
        sender.SendMessage();

        player.ResetKillCooldown();
        if (adjustKillCooldown)
        {
            Main.AllPlayerKillCooldown[player.PlayerId] = cooldown;
            Elapsed[player.PlayerId] = 0f;
        }
        return true;
    }

    /// <summary>ホスト自身がボタンを押したとき</summary>
    public static void OnHostClick(PlayerControl player, IUsePhantomButton role)
    {
        var adjustKillCooldown = true;
        bool? resetCooldown = true;
        role.OnClick(ref adjustKillCooldown, ref resetCooldown);

        if (adjustKillCooldown)
        {
            var cooldown = GetRemainingKillCooldown(player);
            Main.AllPlayerKillCooldown[player.PlayerId] = cooldown;
            Elapsed[player.PlayerId] = 0f;
            player.SetKillTimer(cooldown);
            player.SyncSettings();
        }
        if (resetCooldown == true) player.Data.Role.SetCooldown();
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
internal static class PhantomButtonTickPatch
{
    public static void Postfix(PlayerControl __instance)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInGame) return;
        PhantomButton.Tick(__instance);
    }
}

[HarmonyPatch(typeof(AbilityButton), nameof(AbilityButton.DoClick))]
internal static class PhantomButtonDoClickPatch
{
    public static bool Prefix()
    {
        var player = PlayerControl.LocalPlayer;
        if (!AmongUsClient.Instance.AmHost || HudManager.Instance.AbilityButton.isCoolingDown
            || !player.CanMove || !player.IsAlive()) return true;
        if (player.GetRoleClass() is not IUsePhantomButton role) return true;

        PhantomButton.OnHostClick(player, role);
        return false;
    }
}
