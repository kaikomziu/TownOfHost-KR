using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace TownOfHost.Roles.Madmate;

/// <summary>[TOH-KR] マッドキラー。サイドキラーが作る。サイドキラーが死ぬとインポスターに昇格し、ペットを撫でてキルできる。 SuperNewRoles の仕様を参考に作り直した。</summary>
public sealed class MadKiller : PetAbilityRole
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MadKiller),
            player => new MadKiller(player),
            CustomRoles.MadKiller,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Madmate,
            69600,
            SetupOptionItem,
            "mkl",
            assignInfo: new RoleAssignInfo(CustomRoles.MadKiller, CustomRoleTypes.Madmate) { IsInitiallyAssignableCallBack = () => false }
        );
    public MadKiller(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private bool promoted;
    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool CanUsePet => promoted;
    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(promoted);
    }
    public override void ReceiveRPC(MessageReader reader) => promoted = reader.ReadBoolean();
    public void Promote()
    {
        if (promoted || !Player.IsAlive()) return;
        promoted = true;
        PlayerState.GetByPlayerId(Player.PlayerId).SetCountType(CountTypes.Impostor);
        SendRPC();
        RoleTools.Tell(Player, RoleTools.Title(RoleInfo), GetString("MadKillerPromoted"));
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    protected override bool UseAbility()
    {
        var target = SnrTools.Nearest(Player, 1.5f, p => !p.Is(CustomRoleTypes.Impostor));
        if (target == null) return false;
        return CustomRoleManager.OnCheckMurder(Player, target);
    }
}
