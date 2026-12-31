using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using TownOfHost.Roles.Core;

namespace TownOfHost.Modules;

/// <summary>
/// [TOH-KR] 波動砲の本体(波動砲とジャッカル波動砲で共通)。チャージ中は止まり、撃つと向いている側へビームが出る。
/// SuperNewRoles の SHRWaveCannonController から移植(当たり判定と名前を使った見た目)。
/// 作り方は TownOfHost-Pko のフォーク版の波動砲も参考にした。専用の画像と音は持ってきていない。
/// </summary>
public sealed class WaveCannonBeam
{
    public const float BeamDuration = 2.9f;
    private const float HalfWidth = 1.3f;

    private enum Phase { Idle, Charge, Fire }

    private static readonly Dictionary<byte, WaveCannonBeam> ActiveBeams = new();
    public static bool AnyActive => ActiveBeams.Count > 0;

    [Attributes.GameModuleInitializer]
    public static void Init() => ActiveBeams.Clear();

    private readonly PlayerControl player;
    private readonly System.Func<PlayerControl, bool> canHit;
    private readonly HashSet<byte> attempted = new();
    private Phase phase;
    private float elapsed;
    private float chargeTime;
    private float originalSpeed;
    private Vector2 origin;
    private bool facingLeft;

    public bool Busy => phase != Phase.Idle;

    public WaveCannonBeam(PlayerControl player, System.Func<PlayerControl, bool> canHit)
    {
        this.player = player;
        this.canHit = canHit;
    }

    public bool TryStart(float charge)
    {
        if (Busy || GameStates.IsMeeting || !RoleTools.CanMove(player)) return false;
        phase = Phase.Charge;
        elapsed = 0f;
        chargeTime = charge;
        facingLeft = player.cosmetics.FlipX;
        originalSpeed = Main.AllPlayerSpeed[player.PlayerId];
        Main.AllPlayerSpeed[player.PlayerId] = Main.MinSpeed;
        player.MarkDirtySettings();
        ActiveBeams[player.PlayerId] = this;
        Utils.NotifyRoles(ForceLoop: true);
        return true;
    }

    /// <summary>毎フレーム呼ぶ(ホストのみ)。撃ち終わったら true</summary>
    public bool Tick()
    {
        if (!Busy) return false;
        if (!player.IsAlive() || player.MyPhysics.Animations.IsPlayingAnyLadderAnimation() || player.inMovingPlat)
        {
            Cancel();
            return false;
        }
        elapsed += Time.fixedDeltaTime;
        if (phase == Phase.Charge)
        {
            if (elapsed < chargeTime) return false;
            phase = Phase.Fire;
            elapsed = 0f;
            origin = player.GetTruePosition();
            facingLeft = player.cosmetics.FlipX;
            attempted.Clear();
            Utils.NotifyRoles(ForceLoop: true);
        }
        Hit();
        if (elapsed < BeamDuration) return false;
        Cancel();
        return true;
    }

    private void Hit()
    {
        foreach (var target in Main.AllAlivePlayerControls.ToArray())
        {
            if (target.PlayerId == player.PlayerId || attempted.Contains(target.PlayerId)) continue;
            if (target.Is(CustomRoles.GM) || !RoleTools.CanMove(target) || !canHit(target)) continue;
            var delta = target.GetTruePosition() - origin;
            if ((facingLeft ? -delta.x : delta.x) <= 0f || Mathf.Abs(delta.y) > HalfWidth) continue;
            attempted.Add(target.PlayerId);

            // 相手側の守り(キルを防ぐ役職)は有効にする
            var info = new MurderInfo(player, target, player, target);
            if (target.GetRoleClass()?.OnCheckMurderAsTarget(info) == false || !info.CanKill || !info.DoKill || SnrTools.IsProtected(player, target)) continue;
            PlayerState.GetByPlayerId(target.PlayerId).DeathReason = CustomDeathReason.Evaporated;
            target.SetRealKiller(player);
            target.RpcMurderPlayer(target);
        }
    }

    public void Cancel()
    {
        if (!Busy) return;
        phase = Phase.Idle;
        ActiveBeams.Remove(player.PlayerId);
        Main.AllPlayerSpeed[player.PlayerId] = originalSpeed;
        player.MarkDirtySettings();
        if (!GameStates.IsMeeting) Utils.NotifyRoles(ForceLoop: true);
    }

    /// <summary>チャージ中・発射中の人の名前を、星とビームに置き換える。対象でなければ null</summary>
    public static string NameFor(PlayerControl seer, PlayerControl target)
    {
        if (!ActiveBeams.TryGetValue(target.PlayerId, out var beam) || GameStates.IsMeeting) return null;
        var color = ColorUtility.ToHtmlStringRGB(Palette.PlayerColors[target.Data.DefaultOutfit.ColorId]);
        return beam.Format(color, seer.PlayerId == target.PlayerId);
    }

    // 表示の組み方は SuperNewRoles の FormatBeamName から
    private string Format(string color, bool self)
    {
        if (phase == Phase.Charge)
        {
            var bigStar = $"<size=800%><color=#{color}>★</color></size>";
            const string padding = "　　　";
            return "<line-height=1200%>\n" + (facingLeft ? bigStar + padding : padding + bigStar) + "</line-height>";
        }
        var star = $"<voffset=0.35em><size=800%><color=#{color}>★</color></size></voffset>";
        const string beam = "<color=#00cfff>━━━━━━━</color>";
        const string blank = "<size=1200%>　</size>";
        var starAndBlank = facingLeft ? star + blank : blank + star;
        var line = facingLeft ? beam + beam + starAndBlank : starAndBlank + beam + beam;
        const string hugeBlank = "<alpha=#00>　　　　　　　　　　</alpha>";
        var spacing = self ? "<line-height=4300%>\n" : "<line-height=5300%>\n";
        const string start = "<size=5000%>", end = "</size></line-height>";
        return spacing + (facingLeft
            ? $"{start}{line}{end}{start}{hugeBlank}{end}"
            : $"{start}{hugeBlank}{end}{start}{line}{end}");
    }
}
