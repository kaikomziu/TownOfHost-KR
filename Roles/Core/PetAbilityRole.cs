using System;
using UnityEngine;
using TownOfHost.Patches;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.Core;

/// <summary>[TOH-KR] ペットを撫でて能力を使う役職の共通部分</summary>
public abstract class PetAbilityRole : RoleBase
{
    protected PetAbilityRole(SimpleRoleInfo roleInfo, PlayerControl player, Func<HasTask> hasTasks = null)
        : base(roleInfo, player, hasTasks) { }

    private float readyAt;
    protected virtual float CooldownSeconds => 20f;
    protected virtual bool CanUsePet => true;
    /// <summary>能力を使う。使えたら true(クールダウンが始まる)</summary>
    protected abstract bool UseAbility();

    public override void Add()
    {
        readyAt = Time.time + 10f;
        PetActionManager.Register(Player.PlayerId, OnPet);
    }
    public override void OnDestroy() => PetActionManager.Unregister(Player.PlayerId);
    public override void AfterMeetingTasks() => readyAt = Time.time + CooldownSeconds;

    private void OnPet()
    {
        if (!AmongUsClient.Instance.AmHost || GameStates.IsMeeting || !Player.IsAlive() || !CanUsePet) return;
        if (Time.time < readyAt) return;
        if (UseAbility()) readyAt = Time.time + CooldownSeconds;
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (!Is(seer) || !Is(seen) || isForMeeting || !Player.IsAlive() || !CanUsePet) return "";
        return $"<size=60%>{GetString("PetAbilityHint")}</size>";
    }
}
