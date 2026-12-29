using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using UnityEngine;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using static TownOfHost.Options;
using static TownOfHost.Translator;

namespace TownOfHost.Roles.AddOns;

/// <summary>
/// [TOH-KR] SuperNewRoles の幽霊役職とモディファイアを、ホストだけで動く形に作り直したもの。
/// 幽霊役職は、死んだ人を守護天使にして、守護のボタンを能力のボタンにする。
/// </summary>
public static class SnrAddons
{
    private static readonly CustomRoles[] CrewGhosts = { CustomRoles.Cantera, CustomRoles.GhostMechanic };
    private static readonly CustomRoles[] ImpostorGhosts = { CustomRoles.Mirage, CustomRoles.Revenant };

    private static OptionItem SpelunkerChance;
    private static OptionItem SpelunkerSabotageTime;
    private static OptionItem GuesserShots;
    private static OptionItem GhostCooldown;

    public static void SetupCustomOption()
    {
        Setup(80400, CustomRoles.ModifierHauntedWolf, new(1, 15, 1));
        AddOns.Common.AddOnsAssignData.Create(80410, CustomRoles.ModifierHauntedWolf, true, false, false);

        Setup(80500, CustomRoles.ModifierSpelunker, new(1, 15, 1));
        AddOns.Common.AddOnsAssignData.Create(80510, CustomRoles.ModifierSpelunker, true, true, true);
        SpelunkerChance = IntegerOptionItem.Create(80520, "SpelunkerChance", new(0, 100, 5), 20, TabGroup.Addons, false)
            .SetParent(CustomRoleSpawnChances[CustomRoles.ModifierSpelunker]).SetValueFormat(OptionFormat.Percent);
        SpelunkerSabotageTime = FloatOptionItem.Create(80521, "SpelunkerSabotageTime", new(5f, 90f, 5f), 30f, TabGroup.Addons, false)
            .SetParent(CustomRoleSpawnChances[CustomRoles.ModifierSpelunker]).SetValueFormat(OptionFormat.Seconds);

        Setup(80600, CustomRoles.ModifierGuesser, new(1, 15, 1));
        AddOns.Common.AddOnsAssignData.Create(80610, CustomRoles.ModifierGuesser, true, true, true);
        GuesserShots = IntegerOptionItem.Create(80620, "GuesserShots", new(1, 15, 1), 1, TabGroup.Addons, false)
            .SetParent(CustomRoleSpawnChances[CustomRoles.ModifierGuesser]).SetValueFormat(OptionFormat.Times);

        Setup(80700, CustomRoles.Cantera, new(1, 3, 1));
        GhostCooldown = FloatOptionItem.Create(80720, "GhostAbilityCooldown", new(5f, 120f, 5f), 30f, TabGroup.Addons, false)
            .SetParent(CustomRoleSpawnChances[CustomRoles.Cantera]).SetValueFormat(OptionFormat.Seconds);
        Setup(80800, CustomRoles.GhostMechanic, new(1, 3, 1));
        Setup(80900, CustomRoles.Mirage, new(1, 3, 1));
        Setup(81000, CustomRoles.Revenant, new(1, 3, 1));
    }
    private static void Setup(int id, CustomRoles role, IntegerValueRule count)
        => SetupRoleOptions(id, TabGroup.Addons, role, Utils.GetRoleColor(role), count);

    private sealed class ModGuesser : IGuesser
    {
        public int RemainingShots { get; set; }
        public bool ShotThisMeeting { get; set; }
        public bool CanShootAgain => !ShotThisMeeting;
        public GuessMenu Menu { get; } = new();
    }
    private sealed class Fragile
    {
        public bool Ladder, Platform, Vent;
        public float Sabotage, Grace = 5f;
    }
    private static readonly Dictionary<byte, ModGuesser> guessers = new();
    private static readonly Dictionary<byte, Fragile> fragiles = new();
    /// <summary>死んでからの秒数。負になったら幽霊役職の抽選は済み</summary>
    private static readonly Dictionary<byte, float> deadTime = new();
    private static readonly Dictionary<CustomRoles, int> ghostCounts = new();
    /// <summary>視界の倍率(カンテラは広げ、レヴェナントは奪う)</summary>
    private static readonly Dictionary<byte, (float rate, float until)> sights = new();
    private static readonly HashSet<byte> usedOnce = new();
    private static readonly HashSet<byte> turnDeaths = new();
    private static readonly HashSet<byte> pastDeaths = new();
    private static readonly HashSet<byte> explained = new();

    [GameModuleInitializer]
    public static void Init()
    {
        guessers.Clear(); fragiles.Clear(); deadTime.Clear(); ghostCounts.Clear();
        sights.Clear(); usedOnce.Clear(); turnDeaths.Clear(); pastDeaths.Clear(); explained.Clear();
    }

    public static IGuesser GetGuesser(PlayerControl player)
    {
        if (player == null || !player.Is(CustomRoles.ModifierGuesser)) return null;
        if (!guessers.TryGetValue(player.PlayerId, out var guesser))
            guessers[player.PlayerId] = guesser = new ModGuesser { RemainingShots = GuesserShots.GetInt() };
        return guesser;
    }
    public static bool OnSelectVote(PlayerControl voter, PlayerControl voted)
        => voter.GetRoleClass() is not IGuesser && GetGuesser(voter) is ModGuesser guesser && guesser.Menu.OnSelectVote(voter, guesser, voted);

    public static void OnStartMeeting()
    {
        foreach (var guesser in guessers.Values)
        {
            guesser.ShotThisMeeting = false;
            guesser.Menu.Reset();
        }
        foreach (var fragile in fragiles.Values) { fragile.Grace = 5f; fragile.Sabotage = 0f; }
        pastDeaths.UnionWith(turnDeaths);
        turnDeaths.Clear();
        var changed = sights.Keys.ToArray();
        sights.Clear();
        foreach (var id in changed) Utils.GetPlayerById(id)?.MarkDirtySettings();
        _ = new LateTask(Explain, 3f, "ModifierExplain");
    }

    /// <summary>付いた追加役職の説明を、最初の会議で本人にだけ送る(狼憑きは本人にも教えない)</summary>
    private static void Explain()
    {
        foreach (var player in Main.AllAlivePlayerControls)
            foreach (var role in new[] { CustomRoles.ModifierSpelunker, CustomRoles.ModifierGuesser })
                if (player.Is(role) && explained.Add((byte)(player.PlayerId * 2 + (role == CustomRoles.ModifierGuesser ? 1 : 0))))
                    RoleTools.Tell(player, $"<b>【{GetString(role.ToString())}】</b>", GetString($"{role}InfoLong"));
    }

    private static string GuesserIdMark(PlayerControl seer, PlayerControl seen, bool isForMeeting)
        => seer != null && seer.Is(CustomRoles.ModifierGuesser) && seer.GetRoleClass() is not IGuesser
            ? Guesser.IdMark(seer, seer, seen ?? seer, isForMeeting) : "";

    public static void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost || !GameStates.IsInTask || StartReveal.Active) return;
        var id = player.PlayerId;

        if (sights.TryGetValue(id, out var sight) && Time.time >= sight.until)
        {
            sights.Remove(id);
            player.MarkDirtySettings();
        }
        if (player.Is(CustomRoles.ModifierGuesser)) CustomRoleManager.MarkOthers.Add(GuesserIdMark);
        if (player.IsAlive())
        {
            if (player.Is(CustomRoles.ModifierSpelunker)) Spelunk(player);
            return;
        }
        if (!player.Is(CustomRoles.GM)) TryBecomeGhost(player);
    }

    private static void Spelunk(PlayerControl player)
    {
        if (!fragiles.TryGetValue(player.PlayerId, out var state)) fragiles[player.PlayerId] = state = new();
        var ladder = player.MyPhysics.Animations.IsPlayingAnyLadderAnimation();
        var platform = player.inMovingPlat;
        var me = player.GetTruePosition();
        var vent = ShipStatus.Instance.AllVents.Any(v => Vector2.Distance(me, v.transform.position) < 0.35f);
        if (state.Grace > 0f) state.Grace -= Time.fixedDeltaTime;
        else
        {
            if (ladder && !state.Ladder) TryFall(player, 2.5f);
            if (platform && !state.Platform) TryFall(player, 3f);
            if (vent && !state.Vent) TryFall(player, 0f);
        }
        state.Ladder = ladder; state.Platform = platform; state.Vent = vent;

        var critical = Utils.IsActive(SystemTypes.Reactor) || Utils.IsActive(SystemTypes.Laboratory)
            || Utils.IsActive(SystemTypes.LifeSupp) || Utils.IsActive(SystemTypes.HeliSabotage);
        state.Sabotage = critical ? state.Sabotage + Time.fixedDeltaTime : 0f;
        if (state.Sabotage >= SpelunkerSabotageTime.GetFloat()) { state.Sabotage = 0f; Fall(player, 0f); }
    }
    private static void TryFall(PlayerControl player, float delay)
    {
        if (IRandom.Instance.Next(100) < SpelunkerChance.GetInt()) Fall(player, delay);
    }
    private static void Fall(PlayerControl player, float delay)
    {
        _ = new LateTask(() =>
        {
            if (GameStates.IsMeeting || !player.IsAlive()) return;
            SnrTools.Kill(player, player, CustomDeathReason.Fall);
        }, delay, "ModifierSpelunker");
    }

    private static void TryBecomeGhost(PlayerControl player)
    {
        var id = player.PlayerId;
        if (!pastDeaths.Contains(id)) turnDeaths.Add(id);
        deadTime.TryGetValue(id, out var time);
        if (time < 0f) return;
        time += Time.fixedDeltaTime;
        deadTime[id] = time;
        if (time < 5f) return;
        deadTime[id] = -1f;

        // キルボタンがクルー側の画面にだけ出る役職は、役職を変えると画面がおかしくなるので外す
        if (player.GetCustomRole().GetRoleInfo() is { IsDesyncImpostor: true }) return;
        var pool = player.Is(CustomRoleTypes.Crewmate) ? CrewGhosts : player.Is(CustomRoleTypes.Impostor) ? ImpostorGhosts : null;
        if (pool == null) return;
        foreach (var role in pool.OrderBy(_ => IRandom.Instance.Next(1000)).ToArray())
        {
            if (!role.IsEnable()) continue;
            ghostCounts.TryGetValue(role, out var count);
            if (count >= role.GetCount() || IRandom.Instance.Next(100) >= role.GetChance()) continue;
            ghostCounts[role] = count + 1;
            player.RpcSetCustomRole(role);
            player.RpcSetRole(RoleTypes.GuardianAngel, true);
            player.MarkDirtySettings();
            RoleTools.Tell(player, $"<b>【{GetString(role.ToString())}】</b>", GetString($"{role}InfoLong"));
            _ = new LateTask(() => player.RpcResetAbilityCooldown(), 1f, "GhostRoleCooldown");
            return;
        }
    }

    /// <summary>守護のボタンが押された。幽霊役職の能力として使ったら true(守護はしない)</summary>
    public static bool OnProtect(PlayerControl ghost, PlayerControl target)
    {
        if (ghost.IsAlive()) return false;
        var id = ghost.PlayerId;
        if (ghost.Is(CustomRoles.Cantera)) Sight(target, 2f, 10f);
        else if (ghost.Is(CustomRoles.Revenant)) Sight(target, 0.2f, 6f);
        else if (ghost.Is(CustomRoles.GhostMechanic))
        {
            if (!usedOnce.Contains(id) && TownOfHost.Roles.Crewmate.RepairEngineer.Repair()) usedOnce.Add(id);
        }
        else if (ghost.Is(CustomRoles.Mirage)) CopyBody(ghost);
        else return false;
        _ = new LateTask(() => ghost.RpcResetAbilityCooldown(), 0.3f, "GhostRoleCooldown");
        return true;
    }
    private static void Sight(PlayerControl target, float rate, float seconds)
    {
        if (target == null || !target.IsAlive()) return;
        sights[target.PlayerId] = (rate, Time.time + seconds);
        target.MarkDirtySettings();
    }
    /// <summary>このターンに出た死体を、幽霊のいる場所に 1 つ増やす</summary>
    private static void CopyBody(PlayerControl ghost)
    {
        var body = Object.FindObjectsOfType<DeadBody>().FirstOrDefault(b => turnDeaths.Contains(b.ParentId));
        if (body == null) return;
        var victim = Utils.GetPlayerById(body.ParentId);
        if (victim == null || victim.IsAlive()) return;
        turnDeaths.Remove(victim.PlayerId);
        pastDeaths.Add(victim.PlayerId);
        victim.RpcSnapToForced(ghost.transform.position);
        _ = new LateTask(() => { if (!GameStates.IsMeeting) victim.RpcMurderPlayer(victim); }, 0.3f, "Mirage");
    }

    public static void ApplyGameOptions(PlayerControl player, IGameOptions opt)
    {
        if (!player.IsAlive() && (player.Is(CustomRoles.Cantera) || player.Is(CustomRoles.GhostMechanic)
            || player.Is(CustomRoles.Mirage) || player.Is(CustomRoles.Revenant)))
            AURoleOptions.GuardianAngelCooldown = GhostCooldown.GetFloat();
        if (!sights.TryGetValue(player.PlayerId, out var sight)) return;
        opt.SetFloat(FloatOptionNames.CrewLightMod, opt.GetFloat(FloatOptionNames.CrewLightMod) * sight.rate);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, opt.GetFloat(FloatOptionNames.ImpostorLightMod) * sight.rate);
    }
}
