using System.Collections.Generic;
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
/// [TOH-KR] 鬼。キルするほど次のキルが失敗しやすくなり、狙われてもときどき防ぐ。インポスターが残った状態で生きて終わると追加勝利。TownOfHost_Y の仕様を参考に作り直した。
/// </summary>
public sealed class Ogre : RoleBase, IKiller, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Ogre),
            player => new Ogre(player),
            CustomRoles.Ogre,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            76400,
            SetupOptionItem,
            "ogr",
            "#fe8b04", true
        );
    public Ogre(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem Cooldown;
    private static OptionItem Decay;
    private static OptionItem Guard;
    private static OptionItem CanVent;
    private enum OptionName { OgreDecay, OgreGuard }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Decay = IntegerOptionItem.Create(RoleInfo, 11, OptionName.OgreDecay, new(5, 100, 5), 60, false)
            .SetValueFormat(OptionFormat.Percent);
        Guard = IntegerOptionItem.Create(RoleInfo, 12, OptionName.OgreGuard, new(0, 100, 5), 30, false)
            .SetValueFormat(OptionFormat.Percent);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, false, false);
    }

    private int chance = 100;

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(chance);
    }
    public override void ReceiveRPC(MessageReader reader) => chance = reader.ReadInt32();

    public bool CanUseKillButton() => Player.IsAlive();
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide || !info.CanKill) return;
        if (IRandom.Instance.Next(100) < chance) return;
        info.DoKill = false;
        info.AttemptKiller.SetKillCooldown();
    }
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        chance = Mathf.Max(1, chance * Decay.GetInt() / 100);
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        if (info.IsSuicide || IRandom.Instance.Next(100) >= Guard.GetInt()) return true;
        var killer = info.AttemptKiller;
        info.CanKill = false;
        killer.SetKillCooldown();
        // インポスター以外が狙った時は、返り討ちにする
        if (!killer.Is(CustomRoleTypes.Impostor))
            _ = new LateTask(() =>
            {
                if (GameStates.IsInTask && Player.IsAlive() && killer.IsAlive()) SnrTools.Kill(Player, killer, CustomDeathReason.Kill);
            }, 0.2f, "Ogre");
        return false;
    }
    public bool CheckWin(ref CustomRoles winnerRole)
        => Player.IsAlive() && Main.AllAlivePlayerControls.Any(p => p.Is(CustomRoleTypes.Impostor));
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(RoleInfo.RoleColor, $"({chance}%)");
}
