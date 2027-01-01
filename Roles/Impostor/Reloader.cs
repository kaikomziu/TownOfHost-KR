using System.Collections.Generic;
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
/// [TOH-KR] リローダー。能力ボタンで、残りのキルクールを設定した秒数にできる。回数に限りがある。TownOfHost-K の仕様を参考に作り直した。
/// </summary>
public sealed class Reloader : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Reloader),
            player => new Reloader(player),
            CustomRoles.Reloader,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            74900,
            SetupOptionItem,
            "rld"
        );
    public Reloader(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Cooldown;
    private static OptionItem Reloaded;
    private static OptionItem Uses;
    private enum OptionName { ReloaderKillCooldown, ReloaderUses }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Reloaded = FloatOptionItem.Create(RoleInfo, 11, OptionName.ReloaderKillCooldown, new(2.5f, 60f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Uses = IntegerOptionItem.Create(RoleInfo, 12, OptionName.ReloaderUses, new(1, 15, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int remaining;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("ReloaderButton");
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || remaining <= 0) return;
        AdjustKillCooldown = false;
        ResetCooldown = true;
        remaining--;
        SendRPC();
        _ = new LateTask(() =>
        {
            if (GameStates.IsInTask && Player.IsAlive()) Player.SetKillCooldown(Reloaded.GetFloat());
        }, 0.2f, "Reloader");
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
