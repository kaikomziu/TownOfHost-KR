using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Neutral;

/// <summary>
/// [TOH-KR] ジャガーノート。キルするたびにキルクールが縮む。全員を倒すと単独勝利。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Juggernaut : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Juggernaut),
            player => new Juggernaut(player),
            CustomRoles.Juggernaut,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            53300,
            SetupOptionItem,
            "jgn",
            "#8d0c4a",
            true,
            countType: CountTypes.Juggernaut
        );
    public Juggernaut(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }

    private static OptionItem KillCooldown;
    private static OptionItem Reduce;
    private static OptionItem Minimum;
    private static OptionItem CanVent;
    private static OptionItem ImpostorVision;
    private enum OptionName { JuggernautReduce, JuggernautMinimum }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Reduce = FloatOptionItem.Create(RoleInfo, 11, OptionName.JuggernautReduce, new(2.5f, 30f, 2.5f), 5f, false)
            .SetValueFormat(OptionFormat.Seconds);
        Minimum = FloatOptionItem.Create(RoleInfo, 12, OptionName.JuggernautMinimum, new(2.5f, 30f, 2.5f), 10f, false)
            .SetValueFormat(OptionFormat.Seconds);
        CanVent = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.CanVent, true, false);
        ImpostorVision = BooleanOptionItem.Create(RoleInfo, 14, GeneralOption.ImpostorVision, true, false);
    }

    private int kills;

    public bool CanUseKillButton() => Player.IsAlive();
    public float CalculateKillCooldown() => Mathf.Max(Minimum.GetFloat(), KillCooldown.GetFloat() - Reduce.GetFloat() * kills);
    public bool CanUseImpostorVentButton() => CanVent.GetBool();
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(ImpostorVision.GetBool());

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(kills);
    }
    public override void ReceiveRPC(MessageReader reader) => kills = reader.ReadInt32();

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!AmongUsClient.Instance.AmHost || info.IsSuicide) return;
        kills++;
        SendRPC();
        Player.ResetKillCooldown();
        Player.SyncSettings();
        _ = new LateTask(() => Player.SetKillCooldown(), 0.2f, "Juggernaut");
    }
}
