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
/// [TOH-KR] ダブルキラー。キルボタンとファントムのボタンの2つでキルできる。クールタイムは別々。
/// SuperNewRoles の DoubleKiller(SHR 版)から。ファントムのボタンは、キルが届く距離の一番近い人を倒す(自分は動かない)。
/// </summary>
public sealed class DoubleKiller : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(DoubleKiller),
            player => new DoubleKiller(player),
            CustomRoles.DoubleKiller,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            43600,
            SetupOptionItem,
            "dk"
        );
    public DoubleKiller(PlayerControl player) : base(RoleInfo, player) { }

    private static OptionItem MainCooldown;
    private static OptionItem SubCooldown;
    private static OptionItem LimitSubKill;
    private static OptionItem SubKillCount;
    private static OptionItem OptionCanVent;
    private static OptionItem OptionCanSabotage;
    private enum OptionName { DoubleKillerMainKillCooldown, DoubleKillerSubKillCooldown, DoubleKillerLimitSubKill, DoubleKillerSubKillCount }
    private static void SetupOptionItem()
    {
        MainCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.DoubleKillerMainKillCooldown, new(2.5f, 60f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        SubCooldown = FloatOptionItem.Create(RoleInfo, 11, OptionName.DoubleKillerSubKillCooldown, new(2.5f, 60f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        LimitSubKill = BooleanOptionItem.Create(RoleInfo, 12, OptionName.DoubleKillerLimitSubKill, true, false);
        SubKillCount = IntegerOptionItem.Create(RoleInfo, 13, OptionName.DoubleKillerSubKillCount, new(1, 10, 1), 1, false)
            .SetValueFormat(OptionFormat.Times).SetParent(LimitSubKill);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.CanVent, true, false);
        OptionCanSabotage = BooleanOptionItem.Create(RoleInfo, 15, GeneralOption.CanUseSabotage, true, false);
    }

    private int used;
    private bool CanSubKill => !LimitSubKill.GetBool() || used < SubKillCount.GetInt();

    public float CalculateKillCooldown() => MainCooldown.GetFloat();
    public bool CanUseSabotageButton() => OptionCanSabotage.GetBool();
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt)
        => AURoleOptions.PhantomCooldown = CanSubKill ? SubCooldown.GetFloat() : 200f;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(used);
    }
    public override void ReceiveRPC(MessageReader reader) => used = reader.ReadInt32();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost) return;
        if (!CanSubKill || GameStates.IsMeeting || !Player.IsAlive()) return;

        var center = Player.GetTruePosition();
        var distances = NormalGameOptionsV12.KillDistances;
        var range = distances[Mathf.Clamp(Main.NormalOptions.KillDistance, 0, distances.Length - 1)];
        var target = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM) && !p.Is(CustomRoleTypes.Impostor) && RoleTools.CanMove(p)
                && !Roles.Neutral.Pelican.IsSwallowed(p.PlayerId) && Vector2.Distance(center, p.GetTruePosition()) <= range)
            .OrderBy(p => Vector2.Distance(center, p.GetTruePosition()))
            .FirstOrDefault();
        if (target == null) return;
        // 相手側の守り(キルを防ぐ役職)は有効にする
        var info = new MurderInfo(Player, target, Player, target);
        if (target.GetRoleClass()?.OnCheckMurderAsTarget(info) == false || !info.CanKill || !info.DoKill || TownOfHost.Modules.SnrTools.IsProtected(Player, target)) return;

        used++;
        ResetCooldown = true;
        SendRPC();
        PlayerState.GetByPlayerId(target.PlayerId).DeathReason = CustomDeathReason.Kill;
        target.SetRealKiller(Player);
        target.RpcMurderPlayer(target); // 自分で倒れる形にして、キルボタンのクールに影響しないようにする
        Player.MarkDirtySettings();
        Utils.NotifyRoles();
    }

    bool IUsePhantomButton.IsPhantomRole => CanSubKill;
    public override bool CanUseAbilityButton() => CanSubKill;
    public override string GetProgressText(bool comms = false)
        => LimitSubKill.GetBool() ? Utils.ColorString(CanSubKill ? Palette.ImpostorRed : Color.gray, $"({SubKillCount.GetInt() - used})") : "";
    public override string GetAbilityButtonText() => GetString("DoubleKillerButton");
}
