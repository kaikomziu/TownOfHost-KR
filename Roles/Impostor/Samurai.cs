using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 侍。ファントムのボタン(必殺技)で、周りの人をまとめて斬る。1 ゲームに 1 回。
/// SuperNewRoles の Samurai から移植(ホストだけの MOD で動くように作り直した。演出と画像は持ってきていない)。
/// </summary>
public sealed class Samurai : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Samurai),
            player => new Samurai(player),
            CustomRoles.Samurai,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            42800,
            SetupOptionItem,
            "sam",
            "#ff1919"
        );
    public Samurai(PlayerControl player)
    : base(RoleInfo, player) { }

    private static OptionItem OptionKillCooldown;
    private static OptionItem OptionCooldown;
    private static OptionItem OptionRadius;
    private static OptionItem OptionOnlyCrew;
    private static OptionItem OptionIgnoreWalls;
    private static OptionItem OptionCanVent;
    private static OptionItem OptionCanSabotage;
    enum OptionName { SamuraiRadius, SamuraiOnlyCrew, SamuraiIgnoreWalls }

    private bool used;

    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 11, GeneralOption.Cooldown, new(2.5f, 60f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionRadius = FloatOptionItem.Create(RoleInfo, 12, OptionName.SamuraiRadius, new(1f, 5f, 0.5f), 2f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        OptionOnlyCrew = BooleanOptionItem.Create(RoleInfo, 13, OptionName.SamuraiOnlyCrew, false, false);
        OptionIgnoreWalls = BooleanOptionItem.Create(RoleInfo, 14, OptionName.SamuraiIgnoreWalls, true, false);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 15, GeneralOption.CanVent, true, false);
        OptionCanSabotage = BooleanOptionItem.Create(RoleInfo, 16, GeneralOption.CanUseSabotage, true, false);
    }

    public float CalculateKillCooldown() => OptionKillCooldown.GetFloat();
    public bool CanUseSabotageButton() => OptionCanSabotage.GetBool();
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt)
        => AURoleOptions.PhantomCooldown = used ? 200f : OptionCooldown.GetFloat();

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(used);
    }
    public override void ReceiveRPC(MessageReader reader) => used = reader.ReadBoolean();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost) return;
        if (used || GameStates.IsMeeting || !Player.IsAlive()) return;

        // 斬れる相手がいない時は、回数を使わない
        if (Slash() == 0) return;

        used = true;
        ResetCooldown = true;
        SendRPC();
        Player.MarkDirtySettings();
        Utils.NotifyRoles();
    }

    /// <summary>範囲内の人を斬って、斬れた人数を返す。自分は動かない(相手がその場で死ぬ)</summary>
    private int Slash()
    {
        var center = Player.GetTruePosition();
        var targets = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM) && RoleTools.CanMove(p) && InRange(center, p.GetTruePosition())
                && !(OptionOnlyCrew.GetBool() && p.Is(CustomRoleTypes.Impostor)))
            .ToArray();
        var count = 0;
        foreach (var target in targets)
        {
            // 相手側の守り(キルを防ぐ役職)は有効にする
            var info = new MurderInfo(Player, target, Player, target);
            if (target.GetRoleClass()?.OnCheckMurderAsTarget(info) == false || !info.CanKill || !info.DoKill || TownOfHost.Modules.SnrTools.IsProtected(Player, target)) continue;
            PlayerState.GetByPlayerId(target.PlayerId).DeathReason = CustomDeathReason.Kill;
            target.SetRealKiller(Player);
            target.RpcMurderPlayer(target);
            count++;
        }
        return count;
    }

    private bool InRange(Vector2 center, Vector2 position)
    {
        var offset = position - center;
        if (offset.magnitude > OptionRadius.GetFloat()) return false;
        return OptionIgnoreWalls.GetBool()
            || !PhysicsHelpers.AnyNonTriggersBetween(center, offset.normalized, offset.magnitude, Constants.ShipAndObjectsMask);
    }

    bool IUsePhantomButton.IsPhantomRole => !used;
    public override bool CanUseAbilityButton() => !used;
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(used ? Color.gray : Palette.ImpostorRed, used ? "(0)" : "(1)");
    public override string GetAbilityButtonText() => GetString("SamuraiButton");
}
