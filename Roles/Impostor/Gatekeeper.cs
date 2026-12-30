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
/// [TOH-KR] ゲートキーパー。ペットを撫でると今いる部屋に印を付け、その部屋にいる人数がいつでもわかる。 EHR の仕様を参考に作り直した。
/// </summary>
public sealed class Gatekeeper : PetAbilityRole, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Gatekeeper),
            player => new Gatekeeper(player),
            CustomRoles.Gatekeeper,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            72700,
            SetupOptionItem,
            "gtk"
        );
    public Gatekeeper(PlayerControl player) : base(RoleInfo, player)
    { remaining = Uses.GetInt(); }

    private static OptionItem Uses;
    private static OptionItem MaxRooms;
    private enum OptionName { GatekeeperUses, GatekeeperMaxRooms }
    private static void SetupOptionItem()
    {
        Uses = IntegerOptionItem.Create(RoleInfo, 10, OptionName.GatekeeperUses, new(1, 30, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
        MaxRooms = IntegerOptionItem.Create(RoleInfo, 11, OptionName.GatekeeperMaxRooms, new(1, 6, 1), 3, false)
            .SetValueFormat(OptionFormat.Pieces);
    }

    private int remaining;
    private readonly List<SystemTypes> rooms = new();
    private string status = "";
    private float nextCheck;

    protected override float CooldownSeconds => 5f;
    protected override bool UseAbility()
    {
        var room = Player.GetPlainShipRoom();
        if (remaining <= 0 || room == null || rooms.Contains(room.RoomId)) return false;
        remaining--;
        rooms.Add(room.RoomId);
        if (rooms.Count > MaxRooms.GetInt()) rooms.RemoveAt(0);
        nextCheck = 0f;
        return true;
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || !Player.IsAlive() || rooms.Count == 0) return;
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 1f;
        var inside = Main.AllAlivePlayerControls
            .Where(p => !p.inVent)
            .Select(p => p.GetPlainShipRoom())
            .Where(r => r != null)
            .Select(r => r.RoomId)
            .ToArray();
        var text = string.Join(" / ", rooms.Select(r => $"{DestroyableSingleton<TranslationController>.Instance.GetString(r)} {inside.Count(x => x == r)}"));
        if (text == status) return;
        status = text;
        SendRPC();
        Utils.NotifyRoles(SpecifySeer: Player);
    }

    private void SendRPC()
    {
        using var sender = CreateSender();
        sender.Writer.Write(remaining);
        sender.Writer.Write(status);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        remaining = reader.ReadInt32();
        status = reader.ReadString();
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (isForMeeting || !Is(seer) || !Is(seen) || !Player.IsAlive()) return "";
        var hint = base.GetLowerText(seer, seen, isForMeeting, isForHud);
        return status.Length == 0 ? hint : $"<size=70%>{status}</size>\n{hint}";
    }
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(remaining > 0 ? Palette.ImpostorRed : Color.gray, $"({remaining})");
}
