using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;

namespace TownOfHost.Patches;

// ペットを撫でる操作を役職の能力に使う仕組み(TownOfHost-Pko のフォーク版 Town Of Host-P-P から移植)

/// <summary>ホスト自身がペットを撫でたとき</summary>
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.TryPet))]
internal static class LocalPetPatch
{
    private static readonly Dictionary<byte, long> LastProcess = new();

    public static bool Prefix(PlayerControl __instance)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (GameStates.IsLobby || !__instance.IsAlive()) return true;
        if (__instance.petting) return true;

        __instance.petting = true;

        if (!LastProcess.ContainsKey(__instance.PlayerId))
            LastProcess[__instance.PlayerId] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 2;
        if (LastProcess[__instance.PlayerId] + 1 >= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return true;

        ExternalRpcPetPatch.Prefix(__instance.MyPhysics, (byte)RpcCalls.Pet);

        LastProcess[__instance.PlayerId] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return true;
    }

    public static void Postfix(PlayerControl __instance)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        __instance.petting = false;
    }
}

/// <summary>他の人がペットを撫でたとき</summary>
[HarmonyPatch(typeof(PlayerPhysics), nameof(PlayerPhysics.HandleRpc))]
internal static class ExternalRpcPetPatch
{
    private static readonly Dictionary<byte, long> LastProcess = new();

    public static void Prefix(PlayerPhysics __instance, [HarmonyArgument(0)] byte callID)
    {
        if ((RpcCalls)callID != RpcCalls.Pet) return;
        if (!AmongUsClient.Instance.AmHost) return;
        if (GameStates.IsLobby) return;

        var pc = __instance.myPlayer;
        if (pc == null || !pc.IsAlive()) return;

        if (!LastProcess.ContainsKey(pc.PlayerId))
            LastProcess[pc.PlayerId] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 2;
        if (LastProcess[pc.PlayerId] + 1 >= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return;

        LastProcess[pc.PlayerId] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // 能力を使うだけの人は、撫でる動きを取り消してすぐ動けるようにする
        if (PetActionManager.Handlers.ContainsKey(pc.PlayerId)
            && !pc.AmOwner
            && !pc.inVent
            && !pc.inMovingPlat
            && !pc.walkingToVent
            && !pc.onLadder
            && !__instance.Animations.IsPlayingEnterVentAnimation()
            && !__instance.Animations.IsPlayingAnyLadderAnimation()
            && GameStates.IsInTask)
        {
            CancelPetNow(__instance);
            _ = new LateTask(() => CancelPetNow(__instance), 0.4f, "ExternalRpcPetPatch.CancelPet");
        }

        OnPetUse(pc);
    }

    private static void CancelPetNow(PlayerPhysics physics)
    {
        try { physics.CancelPet(); }
        catch { }

        try
        {
            MessageWriter w = AmongUsClient.Instance.StartRpcImmediately(
                physics.NetId, (byte)RpcCalls.CancelPet, SendOption.None);
            AmongUsClient.Instance.FinishRpcImmediately(w);
        }
        catch { }
    }

    private static void OnPetUse(PlayerControl pc)
    {
        if (GameStates.IsLobby || GameStates.IsMeeting) return;
        if (pc.inVent || pc.inMovingPlat || pc.onLadder || pc.walkingToVent) return;
        if (pc.MyPhysics.Animations.IsPlayingEnterVentAnimation()) return;
        if (pc.MyPhysics.Animations.IsPlayingAnyLadderAnimation()) return;

        if (PetActionManager.Handlers.TryGetValue(pc.PlayerId, out var handler))
        {
            Logger.Info($"{pc.GetNameWithRole()} がペットを撫でて能力を使用", "PetAction");
            handler.Invoke();
        }
    }
}

public static class PetActionManager
{
    private const string DefaultPetIdForPetAction = "pet_test";

    public static readonly Dictionary<byte, Action> Handlers = new();

    [TownOfHost.Attributes.GameModuleInitializer]
    public static void Init() => Handlers.Clear(); // 途中で部屋を抜けた試合の残りを消す

    public static void Register(byte playerId, Action action)
    {
        Handlers[playerId] = action;
        EnsureDefaultPet(playerId);
    }

    public static void Unregister(byte playerId) => Handlers.Remove(playerId);

    /// <summary>ペットを持っていないと撫でられないので、能力にペットを使う人には自動で付ける(設定で切れる)</summary>
    public static void EnsureDefaultPet(byte playerId)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (!Options.AutoGrantPet.GetBool()) return;
        if (!GameStates.IsInGame || GameStates.IsLobby) return;
        if (!Handlers.ContainsKey(playerId)) return;

        var pc = Utils.GetPlayerById(playerId);
        if (pc == null || !pc.IsAlive() || HasPet(pc)) return;

        pc.RpcSetPet(DefaultPetIdForPetAction);
        if (Camouflage.PlayerSkins.TryGetValue(playerId, out var outfit))
            outfit.PetId = DefaultPetIdForPetAction;

        Logger.Info($"{pc.GetNameWithRole()} にペットを自動付与", "PetAction");
    }

    public static void EnsureDefaultPetForAll()
    {
        foreach (var pc in Main.AllAlivePlayerControls)
            EnsureDefaultPet(pc.PlayerId);
    }

    private static bool HasPet(PlayerControl pc)
    {
        var petId = (pc.Data?.DefaultOutfit?.PetId ?? "").ToLowerInvariant();
        return petId is not ("" or "none" or "pet_none" or "pet_emptypet" or "pet_enmptypet");
    }
}

[HarmonyPatch(typeof(IntroCutscene), nameof(IntroCutscene.OnDestroy))]
internal static class AutoPetAssignPatch
{
    public static void Postfix()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        _ = new LateTask(PetActionManager.EnsureDefaultPetForAll, 0.6f, "AutoPetAssignAfterIntro");
        _ = new LateTask(PetActionManager.EnsureDefaultPetForAll, 2f, "AutoPetAssignAfterIntroRetry");
    }
}

[HarmonyPatch(typeof(ExileController), nameof(ExileController.WrapUp))]
internal static class AfterMeetingPetAssignPatch
{
    public static void Postfix()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        _ = new LateTask(PetActionManager.EnsureDefaultPetForAll, 1.5f, "AfterMeetingPetAssign");
    }
}
