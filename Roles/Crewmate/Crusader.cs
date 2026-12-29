using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Crewmate;

/// <summary>
/// [TOH-KR] クルセイダー。キルボタンで 1 人を守る。その人を襲った相手は返り討ちになる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Crusader : RoleBase, IKiller, IShowsTargetMarks
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Crusader),
            player => new Crusader(player),
            CustomRoles.Crusader,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Crewmate,
            62300,
            SetupOptionItem,
            "cru13",
            "#457b9d",
            true
        );
    public Crusader(PlayerControl player) : base(RoleInfo, player, () => HasTask.False)
    { }
    private static OptionItem Cooldown;
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(0f, 60f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    private byte wardId = byte.MaxValue;
    public bool IsKiller => false;
    public bool CanUseKillButton() => Player.IsAlive();
    public float CalculateKillCooldown() => Cooldown.GetFloat();
    public bool CanUseImpostorVentButton() => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || info.IsSuicide) return;
        info.DoKill = false;
        wardId = info.AttemptTarget.PlayerId;
        info.AttemptKiller.SetKillCooldown();
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    /// <summary>守られている人が襲われたら、襲った側を倒して true(ホストだけ)</summary>
    public static bool TryCounter(PlayerControl killer, PlayerControl target)
    {
        foreach (var pc in Main.AllAlivePlayerControls)
        {
            if (pc.GetRoleClass() is not Crusader crusader || crusader.wardId != target.PlayerId) continue;
            crusader.wardId = byte.MaxValue;
            PlayerState.GetByPlayerId(killer.PlayerId).DeathReason = CustomDeathReason.Kill;
            killer.SetRealKiller(pc);
            killer.RpcMurderPlayer(killer);
            return true;
        }
        return false;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return Is(seer) && seen.PlayerId == wardId ? Utils.ColorString(RoleInfo.RoleColor, "✜") : "";
    }
}
