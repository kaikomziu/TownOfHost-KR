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

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] トランスポーター。シェイプシフトの画面で 2 人を順に選ぶと、位置が入れ替わる。
/// 役職の案は Town of Us の Transporter から(コードは新しく作ったもの)。
/// </summary>
public sealed class Transporter : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Transporter),
            player => new Transporter(player),
            CustomRoles.Transporter,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Crewmate,
            42500,
            SetupOptionItem,
            "tp",
            "#00bfff",
            true, // 本人の画面だけインポスター側の役職にして、シェイプシフトのボタンを使う
            introSound: () => GetIntroSound(RoleTypes.Crewmate)
        );
    public Transporter(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False)
    {
        remaining = OptionUses.GetInt();
    }
    private static OptionItem OptionUses;
    private static OptionItem OptionCooldown;
    enum OptionName { TransporterUses }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.TransporterUses, new(1, 15, 1), 3, false)
            .SetValueFormat(OptionFormat.Times);
    }
    private int remaining;
    private byte first = byte.MaxValue;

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
    public override string GetAbilityButtonText() => GetString("TransporterButton");
    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting) return false;
        if (!Player.IsAlive() || remaining <= 0) return false;
        if (target == null || !target.IsAlive() || target.Is(CustomRoles.GM)) return false;

        var a = first == byte.MaxValue ? null : Utils.GetPlayerById(first);
        if (a == null || !a.IsAlive() || a.PlayerId == target.PlayerId)
        {
            // 1 人目(同じ人をもう一度選ぶと取り消し)
            first = a != null && a.PlayerId == target.PlayerId ? byte.MaxValue : target.PlayerId;
            Utils.NotifyRoles(SpecifySeer: Player);
            return false;
        }
        first = byte.MaxValue;
        if (!RoleTools.CanMove(a) || !RoleTools.CanMove(target))
        {
            Utils.NotifyRoles(SpecifySeer: Player);
            return false;
        }
        Vector2 from = a.transform.position;
        Vector2 to = target.transform.position;
        a.RpcSnapToForced(to);
        target.RpcSnapToForced(from);
        remaining--;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} が {a.GetNameWithRole()} と {target.GetNameWithRole()} を入れ替えた", "Transporter");
        Player.RpcResetAbilityCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target) => first = byte.MaxValue;
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || first == byte.MaxValue || !Is(seer) || !Is(seen)) return "";
        return Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("TransporterFirst"), RoleTools.Name(first)));
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Color.yellow : Color.gray, $"({remaining})");

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();
}
