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
/// [TOH-KR] チャージャー。キルボタンで力をため、能力ボタンで一番近い相手をキルする。ためた数だけ続けてキルできる。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Charger : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Charger),
            player => new Charger(player),
            CustomRoles.Charger,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            75400,
            SetupOptionItem,
            "chg"
        );
    public Charger(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem ChargeCooldown;
    private static OptionItem ChargeCount;
    private enum OptionName { ChargerChargeCooldown, ChargerChargeCount }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ChargeCooldown = FloatOptionItem.Create(RoleInfo, 11, OptionName.ChargerChargeCooldown, new(0.5f, 30f, 0.5f), 2.5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        ChargeCount = IntegerOptionItem.Create(RoleInfo, 12, OptionName.ChargerChargeCount, new(1, 30, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
    }

    private int charge;
    private int stock;
    private bool shooting;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(charge);
        sender.Writer.Write(stock);
    }
    public override void ReceiveRPC(MessageReader reader) => (charge, stock) = (reader.ReadInt32(), reader.ReadInt32());

    public float CalculateKillCooldown() => ChargeCooldown.GetFloat();
    public override void ApplyGameOptions(IGameOptions opt) => AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    public override string GetAbilityButtonText() => GetString("ChargerButton");
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (shooting || info.IsSuicide) return;
        info.DoKill = false;
        if (++charge >= ChargeCount.GetInt()) { charge = 0; stock++; }
        SendRPC();
        info.AttemptKiller.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = true;
        ResetCooldown = false;
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || stock <= 0 || !RoleTools.CanMove(Player)) return;
        var range = NormalGameOptionsV12.KillDistances[Mathf.Clamp(Main.NormalOptions.KillDistance, 0, 2)];
        var from = Player.GetTruePosition();
        var target = Main.AllAlivePlayerControls
            .Where(p => p.PlayerId != Player.PlayerId && !p.inVent && !p.Is(CustomRoleTypes.Impostor)
                && Vector2.Distance(from, p.GetTruePosition()) <= range)
            .OrderBy(p => Vector2.Distance(from, p.GetTruePosition()))
            .FirstOrDefault();
        if (target == null) return;
        ResetCooldown = true;
        shooting = true;
        if (CustomRoleManager.OnCheckMurder(Player, target)) stock--;
        shooting = false;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(stock > 0 ? Palette.ImpostorRed : Color.gray, $"〈{stock}〉")
         + Utils.ColorString(Color.yellow, $"({charge}/{ChargeCount.GetInt()})");
}
