using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] アベンジャー。最初に決まる復讐相手を自分でキルして生き残ると、勝利を横取りする。
/// 相手がほかの理由で死ぬと自分も死ぬ。Nebula on the Ship の Avenger から
/// (元はラバーズの片方が倒されると変化する役職。ここでは最初から配られる)。
/// </summary>
public sealed class Avenger : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Avenger),
            player => new Avenger(player),
            CustomRoles.Avenger,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            52400,
            SetupOptionItem,
            "ave",
            "#8d6f83",
            true
        );
    public Avenger(PlayerControl player) : base(RoleInfo, player, () => HasTask.False) { }

    private static OptionItem KillCooldown;
    private static OptionItem TellTarget;
    private static OptionItem OptionCanVent;
    private enum OptionName { AvengerTellTarget }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 60f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        TellTarget = BooleanOptionItem.Create(RoleInfo, 11, OptionName.AvengerTellTarget, true, false);
        OptionCanVent = BooleanOptionItem.Create(RoleInfo, 12, GeneralOption.CanVent, false, false);
    }

    private byte targetId = byte.MaxValue;
    private bool avenged;
    private string shown = "";

    public float CalculateKillCooldown() => KillCooldown.GetFloat();
    public bool CanUseSabotageButton() => false;
    public bool CanUseImpostorVentButton() => OptionCanVent.GetBool();
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => OptionCanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
        sender.Writer.Write(avenged);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        targetId = reader.ReadByte();
        avenged = reader.ReadBoolean();
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.AttemptTarget.PlayerId != targetId) return;
        avenged = true;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !Player.IsAlive() || StartReveal.Active || avenged) return;
        if (targetId == byte.MaxValue)
        {
            var candidates = Main.AllAlivePlayerControls
                .Where(p => p.PlayerId != Player.PlayerId && !p.Is(CustomRoles.GM)).ToArray();
            if (candidates.Length == 0) return;
            var picked = candidates[IRandom.Instance.Next(candidates.Length)];
            targetId = picked.PlayerId;
            SendRPC();
            if (TellTarget.GetBool()) RoleTools.Tell(picked, RoleTools.Title(RoleInfo), GetString("AvengerTargetMessage"));
            Utils.NotifyRoles(SpecifySeer: Player);
            return;
        }
        var target = Utils.GetPlayerById(targetId);
        if (target == null || !target.IsAlive())
        {
            // 自分でキルする前に相手が死んだ
            PlayerState.GetByPlayerId(Player.PlayerId).DeathReason = CustomDeathReason.Suicide;
            Player.RpcMurderPlayer(Player);
            return;
        }
        var next = RoleTools.Arrow(Player.transform.position, target.transform.position);
        if (next == shown) return;
        shown = next;
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>勝利を横取りできる状態か</summary>
    public bool CanSteal() => Player.IsAlive() && avenged;

    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive() || targetId == byte.MaxValue) return "";
        return Utils.ColorString(RoleInfo.RoleColor,
            avenged ? GetString("AvengerDone") : string.Format(GetString("AvengerTarget"), RoleTools.Name(targetId), shown));
    }
}
