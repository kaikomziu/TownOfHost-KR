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
/// [TOH-KR] 郵便屋。シェイプシフトの画面で 1 人を選ぶと、次の会議でその人にだけ「郵便屋は自分」と届く。
/// チャットに打つと全員に見えるので、本文は自由に書けない形にした。
/// </summary>
public sealed class Postman : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Postman),
            player => new Postman(player),
            CustomRoles.Postman,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Crewmate,
            42400,
            SetupOptionItem,
            "pm",
            "#e4572e",
            true, // 本人の画面だけインポスター側の役職にして、シェイプシフトのボタンを使う
            introSound: () => GetIntroSound(RoleTypes.Crewmate)
        );
    public Postman(PlayerControl player)
    : base(RoleInfo, player, () => HasTask.False)
    {
        remaining = OptionUses.GetInt();
    }
    private static OptionItem OptionUses;
    private static OptionItem OptionCooldown;
    enum OptionName { PostmanUses }
    private static void SetupOptionItem()
    {
        OptionCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionUses = IntegerOptionItem.Create(RoleInfo, 11, OptionName.PostmanUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }
    private int remaining;
    private byte destination = byte.MaxValue;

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
    public override string GetAbilityButtonText() => GetString("PostmanButton");
    public override bool OnCheckShapeshift(PlayerControl target, ref bool animate)
    {
        animate = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting) return false;
        if (!Player.IsAlive() || remaining <= 0) return false;
        if (target == null || !target.IsAlive() || target.PlayerId == Player.PlayerId || target.Is(CustomRoles.GM)) return false;
        destination = target.PlayerId;
        Utils.NotifyRoles(SpecifySeer: Player);
        return false;
    }
    public override void OnStartMeeting()
    {
        if (!AmongUsClient.Instance.AmHost || destination == byte.MaxValue) return;
        var id = destination;
        destination = byte.MaxValue;
        _ = new LateTask(() =>
        {
            var target = Utils.GetPlayerById(id);
            if (!Player.IsAlive() || target == null || !target.IsAlive()) return;
            remaining--;
            SendRPC();
            RoleTools.Tell(target, RoleTools.Title(RoleInfo), string.Format(GetString("PostmanLetter"), RoleTools.Name(Player.PlayerId)));
            RoleTools.Tell(Player, RoleTools.Title(RoleInfo), string.Format(GetString("PostmanDelivered"), RoleTools.Name(id)));
        }, 6f, "PostmanDeliver");
    }
    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (isForMeeting || destination == byte.MaxValue || !Is(seer) || !Is(seen)) return "";
        return Utils.ColorString(RoleInfo.RoleColor, string.Format(GetString("PostmanTo"), RoleTools.Name(destination)));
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
