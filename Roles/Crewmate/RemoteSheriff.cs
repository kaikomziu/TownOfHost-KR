using AmongUs.GameOptions;
using Hazel;
using UnityEngine;

using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] リモートシェリフ。シェイプシフトの画面で選んだ相手を、離れたまま撃つ。撃てない相手なら自分が死ぬ。
/// 役職の案は SuperNewRoles の RemoteSheriff から(コードは新しく作ったもの)。
/// </summary>
public sealed class RemoteSheriff : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(RemoteSheriff),
            player => new RemoteSheriff(player),
            CustomRoles.RemoteSheriff,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Crewmate,
            41800,
            SetupOptionItem,
            "rs",
            "#f8cd46",
            true, // 本人の画面だけインポスター側の役職にして、シェイプシフトのボタンを使う
            introSound: () => GetIntroSound(RoleTypes.Crewmate)
        );
    public RemoteSheriff(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        remainingShots = OptionShots.GetInt();
    }
    private static OptionItem OptionShots;
    private static OptionItem OptionCooldown;
    private static OptionItem OptionKillMadmate;
    private static OptionItem OptionKillNeutral;
    enum OptionName
    {
        RemoteSheriffShots,
        NewSheriffKillMadmate,
        NewSheriffKillNeutral
    }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionShots = IntegerOptionItem.Create(RoleInfo, 11, OptionName.RemoteSheriffShots, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
        OptionKillMadmate = BooleanOptionItem.Create(RoleInfo, 12, OptionName.NewSheriffKillMadmate, true, false);
        OptionKillNeutral = BooleanOptionItem.Create(RoleInfo, 13, OptionName.NewSheriffKillNeutral, true, false);
    }

    private int remainingShots;

    // キルボタンは使わせない(撃つのはシェイプシフトの画面だけ)
    public bool CanUseKillButton() => false;
    public float CalculateKillCooldown() => 255f;
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (Is(info.AttemptKiller) && !info.IsSuicide) info.DoKill = false;
    }
    public override void ApplyGameOptions(IGameOptions opt)
    {
        opt.SetVision(false);
        AURoleOptions.ShapeshifterCooldown = OptionCooldown.GetFloat();
    }
    public override string GetAbilityButtonText() => GetString("RemoteSheriffButton");
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remainingShots > 0 ? Color.yellow : Color.gray, $"({remainingShots})");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remainingShots);
    }
    public override void ReceiveRPC(MessageReader reader) => remainingShots = reader.ReadInt32();

    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        // 変身はさせない
        animate = false;
        if (!AmongUsClient.Instance.AmHost) return false;
        if (!Player.IsAlive() || GameStates.IsMeeting || remainingShots <= 0) return false;
        if (target == null || !target.IsAlive() || target.PlayerId == Player.PlayerId || target.Is(CustomRoles.GM)) return false;

        remainingShots--;
        SendRPC();
        var success = SheriffTarget.CanKill(target, OptionKillMadmate.GetBool(), OptionKillNeutral.GetBool());
        Logger.Info($"{Player.GetNameWithRole()} が {target.GetNameWithRole()} を撃った => {(success ? "成功" : "誤射")}", "RemoteSheriff");
        var dead = success ? target : Player;
        PlayerState.GetByPlayerId(dead.PlayerId).DeathReason = success ? CustomDeathReason.Kill : CustomDeathReason.Misfire;
        dead.SetRealKiller(Player);
        dead.RpcMurderPlayer(dead);
        Player.RpcResetAbilityCooldown();
        Utils.NotifyRoles();
        return false;
    }
}
