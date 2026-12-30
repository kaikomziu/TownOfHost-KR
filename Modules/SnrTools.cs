using System.Linq;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

/// <summary>[TOH-KR] SuperNewRoles から移植した役職で使う共通の処理(ホストだけで呼ぶ)</summary>
public static class SnrTools
{
    /// <summary>いちばん近い生きている相手</summary>
    public static PlayerControl Nearest(PlayerControl from, float range, System.Func<PlayerControl, bool> filter = null)
    {
        var pos = from.GetTruePosition();
        return Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != from.PlayerId && !p.inVent && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId) && (filter == null || filter(p)))
            .Select(p => (p, d: Vector2.Distance(pos, p.GetTruePosition())))
            .Where(x => x.d <= range)
            .OrderBy(x => x.d)
            .Select(x => x.p)
            .FirstOrDefault();
    }
    /// <summary>途中で役職を変えてもよい相手か(キルボタンがクルー側の画面にだけ出る役職やインポスターは変えない)</summary>
    public static bool CanConvert(PlayerControl target)
    {
        var role = target.GetCustomRole();
        if (role.IsImpostorTeam() || role == CustomRoles.GM) return false;
        return role.GetRoleInfo() is not { IsDesyncImpostor: true };
    }
    public static void Convert(PlayerControl target, CustomRoles role)
    {
        var had = target.GetRoleClass() != null;
        target.RpcSetCustomRole(role);
        // 役職クラスの無い素の役職からの変更では、ここで作る
        if (!had) CustomRoleManager.CreateInstance(role, target);
        target.MarkDirtySettings();
        GameData.Instance.RecomputeTaskCounts();
        var info = role.GetRoleInfo();
        if (info != null) RoleTools.Tell(target, RoleTools.Title(info), Translator.GetString($"{role}Info"));
        Utils.NotifyRoles(NoCache: true);
    }
    /// <summary>死体を残さずに倒す(手の届かない場所へ飛ばしてから)</summary>
    public static void Vanish(PlayerControl killer, PlayerControl target, CustomDeathReason reason, Vector2? bodyAt = null)
    {
        if (IsProtected(killer, target)) return;
        target.RpcSnapToForced(bodyAt ?? new Vector2(-60f, -60f));
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !target.IsAlive()) return;
            Kill(killer, target, reason);
        }, 0.3f, "SnrVanish");
    }
    /// <summary>相手をその場で倒す(キルした人は動かない)</summary>
    public static void Kill(PlayerControl killer, PlayerControl target, CustomDeathReason reason)
    {
        if (IsProtected(killer, target)) return;
        PlayerState.GetByPlayerId(target.PlayerId).DeathReason = reason;
        target.SetRealKiller(killer);
        target.RpcMurderPlayer(target);
    }
    /// <summary>メディックや狩人に守られているか(自分で死ぬ時は守れない)</summary>
    private static bool IsProtected(PlayerControl killer, PlayerControl target)
        => killer.PlayerId != target.PlayerId && (Roles.Crewmate.Medic.IsShielded(target) || Roles.Crewmate.Huntsman.IsGuarded(target) || Roles.Neutral.Survivor.IsShielded(target) || Roles.Neutral.Squatter.IsShielded(target));
    /// <summary>見た目だけを着せ替える(名前は変わらない)</summary>
    public static void Disguise(PlayerControl target, NetworkedPlayerInfo.PlayerOutfit outfit)
    {
        var sender = CustomRpcSender.Create(name: "SnrTools.Disguise");
        target.SetColor(outfit.ColorId);
        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetColor).Write(target.Data.NetId).Write(outfit.ColorId).EndRpc();
        target.SetHat(outfit.HatId, outfit.ColorId);
        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetHatStr).Write(outfit.HatId).Write(target.GetNextRpcSequenceId(RpcCalls.SetHatStr)).EndRpc();
        target.SetSkin(outfit.SkinId, outfit.ColorId);
        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetSkinStr).Write(outfit.SkinId).Write(target.GetNextRpcSequenceId(RpcCalls.SetSkinStr)).EndRpc();
        target.SetVisor(outfit.VisorId, outfit.ColorId);
        sender.AutoStartRpc(target.NetId, (byte)RpcCalls.SetVisorStr).Write(outfit.VisorId).Write(target.GetNextRpcSequenceId(RpcCalls.SetVisorStr)).EndRpc();
        sender.SendMessage();
    }
}
