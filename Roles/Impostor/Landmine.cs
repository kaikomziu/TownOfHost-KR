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
/// [TOH-KR] 地雷魔。ペットを撫でると足元に地雷を置く。次に踏んだインポスター以外の人が死ぬ。
/// </summary>
public sealed class Landmine : PetAbilityRole, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Landmine),
            player => new Landmine(player),
            CustomRoles.Landmine,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            73300,
            SetupOptionItem,
            "lmn"
        );
    public Landmine(PlayerControl player) : base(RoleInfo, player)
    { }

    private static OptionItem Cooldown;
    private static OptionItem MaxMines;
    private static OptionItem Range;
    private enum OptionName { LandmineMax, LandmineRange }
    private static void SetupOptionItem()
    {
        Cooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.Cooldown, new(2.5f, 180f, 2.5f), 25f, false)
            .SetValueFormat(OptionFormat.Seconds);
        MaxMines = IntegerOptionItem.Create(RoleInfo, 11, OptionName.LandmineMax, new(1, 6, 1), 2, false)
            .SetValueFormat(OptionFormat.Pieces);
        Range = FloatOptionItem.Create(RoleInfo, 12, OptionName.LandmineRange, new(0.25f, 2f, 0.25f), 0.75f, false);
    }

    /// <summary>置いてから、また会議が終わってから、踏んでも爆発しない秒数</summary>
    private const float Arm = 5f;
    private readonly List<(Vector2 Position, float ArmedAt)> mines = new();
    private int count;

    protected override float CooldownSeconds => Cooldown.GetFloat();
    protected override bool UseAbility()
    {
        if (!RoleTools.CanMove(Player)) return false;
        mines.Add((Player.GetTruePosition(), Time.time + Arm));
        if (mines.Count > MaxMines.GetInt()) mines.RemoveAt(0);
        Changed();
        return true;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || mines.Count == 0) return;
        for (var i = mines.Count - 1; i >= 0; i--)
        {
            var (position, armedAt) = mines[i];
            if (Time.time < armedAt) continue;
            var victim = Main.AllAlivePlayerControls.FirstOrDefault(p => !p.Is(CustomRoleTypes.Impostor) && RoleTools.CanMove(p)
                && Vector2.Distance(position, p.GetTruePosition()) <= Range.GetFloat());
            if (victim == null) continue;
            mines.RemoveAt(i);
            SnrTools.Kill(Player, victim, CustomDeathReason.Landmine);
            Changed();
        }
    }
    public override void AfterMeetingTasks()
    {
        base.AfterMeetingTasks();
        for (var i = 0; i < mines.Count; i++) mines[i] = (mines[i].Position, Time.time + Arm);
    }
    private void Changed()
    {
        count = mines.Count;
        using (var sender = CreateSender()) sender.Writer.Write(count);
        Utils.NotifyRoles(SpecifySeer: Player);
    }
    public override void ReceiveRPC(MessageReader reader) => count = reader.ReadInt32();
    public override string GetProgressText(bool comms = false)
        => Utils.ColorString(Palette.ImpostorRed, $"({count}/{MaxMines.GetInt()})");
}
