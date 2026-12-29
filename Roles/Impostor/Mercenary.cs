using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] 傭兵。キルクールは短いが、決まった秒数のうちに次のキルをしないと死ぬ。EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Mercenary : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Mercenary),
            player => new Mercenary(player),
            CustomRoles.Mercenary,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            46600,
            SetupOptionItem,
            "mrc"
        );
    public Mercenary(PlayerControl player) : base(RoleInfo, player)
    { timer = TimeLimit.GetFloat(); }

    private static OptionItem KillCooldown;
    private static OptionItem TimeLimit;
    private enum OptionName { MercenaryTimeLimit }
    private static void SetupOptionItem()
    {
        KillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        TimeLimit = FloatOptionItem.Create(RoleInfo, 11, OptionName.MercenaryTimeLimit, new(20f, 300f, 5f), 60f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private float timer;
    private int shown;

    public float CalculateKillCooldown() => KillCooldown.GetFloat();

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (!info.IsSuicide) timer = TimeLimit.GetFloat();
    }
    public override void AfterMeetingTasks() => timer = TimeLimit.GetFloat();
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || StartReveal.Active || !player.IsAlive()) return;
        timer -= Time.fixedDeltaTime;
        if (timer <= 0f)
        {
            PlayerState.GetByPlayerId(player.PlayerId).DeathReason = CustomDeathReason.Suicide;
            player.RpcMurderPlayer(player);
            return;
        }
        // 残り時間は 5 秒ごとに送り直す
        var next = ((int)timer + 4) / 5 * 5;
        if (next == shown) return;
        shown = next;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(shown);
    }
    public override void ReceiveRPC(MessageReader reader) => shown = reader.ReadInt32();

    public override string GetSuffix(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return !isForMeeting && Is(seer) && Is(seen) && Player.IsAlive() && shown > 0 ? Utils.ColorString(Palette.ImpostorRed, $"\n⌛{shown}") : "";
    }
}
