using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

/// <summary>
/// [TOH-KR] クリーナー。回数が残っている間は、通報する代わりに死体を掃除して、通報できなくする。
/// Nebula on the Ship の Cleaner から。ホストだけでは死体を消せないので、見た目は残る。
/// </summary>
public sealed class Cleaner : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Cleaner),
            player => new Cleaner(player),
            CustomRoles.Cleaner,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            44300,
            SetupOptionItem,
            "cln"
        );
    public Cleaner(PlayerControl player) : base(RoleInfo, player) => remaining = MaxUses.GetInt();

    private static OptionItem MaxUses;
    private static OptionItem SyncKillCooldown;
    private enum OptionName { CleanerUses, CleanerSyncKillCooldown }
    private static void SetupOptionItem()
    {
        MaxUses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.CleanerUses, new(1, 10, 1), 2, false)
            .SetValueFormat(OptionFormat.Times);
        SyncKillCooldown = BooleanOptionItem.Create(RoleInfo, 11, OptionName.CleanerSyncKillCooldown, true, false);
    }

    private static readonly HashSet<byte> cleaned = new();
    private int remaining;

    [GameModuleInitializer]
    public static void Init() => cleaned.Clear();

    /// <summary>この人の死体は通報できないことにする(スカベンジャーも使う)</summary>
    public static void MarkUnreportable(byte playerId) => cleaned.Add(playerId);

    public static bool BlockReport(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (cleaned.Contains(target.PlayerId)) return true;
        if (reporter.GetRoleClass() is not Cleaner cleaner || cleaner.remaining <= 0) return false;
        cleaner.Clean(target.PlayerId);
        return true;
    }
    private void Clean(byte targetId)
    {
        cleaned.Add(targetId);
        remaining--;
        SendRPC();
        Logger.Info($"{Player.GetNameWithRole()} が死体を掃除した(残り{remaining})", "Cleaner");
        if (SyncKillCooldown.GetBool()) Player.SetKillCooldown();
        else Player.KillFlash();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
    }
    public override void ReceiveRPC(MessageReader reader) => remaining = reader.ReadInt32();

    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
