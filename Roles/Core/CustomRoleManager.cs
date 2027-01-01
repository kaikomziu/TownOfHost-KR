using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Hazel;
using Il2CppSystem.Text;

using AmongUs.GameOptions;
using TownOfHost.Attributes;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.AddOns.Common;

namespace TownOfHost.Roles.Core;

public static class CustomRoleManager
{
    public static Type[] AllRolesClassType;
    public static Dictionary<CustomRoles, SimpleRoleInfo> AllRolesInfo = new(CustomRolesHelper.AllRoles.Length);
    public static Dictionary<byte, RoleBase> AllActiveRoles = new(15);

    public static SimpleRoleInfo GetRoleInfo(this CustomRoles role) => AllRolesInfo.ContainsKey(role) ? AllRolesInfo[role] : null;
    public static RoleBase GetRoleClass(this PlayerControl player) => GetByPlayerId(player.PlayerId);
    public static RoleBase GetByPlayerId(byte playerId) => AllActiveRoles.TryGetValue(playerId, out var roleBase) ? roleBase : null;
    public static void Do<T>(this List<T> list, Action<T> action) => list.ToArray().Do(action);
    // == CheckMurder関連処理 ==
    public static Dictionary<byte, MurderInfo> CheckMurderInfos = new();
    /// <summary>
    ///
    /// </summary>
    /// <param name="attemptKiller">実際にキルを行ったプレイヤー 不変</param>
    /// <param name="attemptTarget">>Killerが実際にキルを行おうとしたプレイヤー 不変</param>
    public static bool OnCheckMurder(PlayerControl attemptKiller, PlayerControl attemptTarget)
        => OnCheckMurder(attemptKiller, attemptTarget, attemptKiller, attemptTarget);
    /// <summary>
    ///
    /// </summary>
    /// <param name="attemptKiller">実際にキルを行ったプレイヤー 不変</param>
    /// <param name="attemptTarget">>Killerが実際にキルを行おうとしたプレイヤー 不変</param>
    /// <param name="appearanceKiller">見た目上でキルを行うプレイヤー 可変</param>
    /// <param name="appearanceTarget">見た目上でキルされるプレイヤー 可変</param>
    public static bool OnCheckMurder(PlayerControl attemptKiller, PlayerControl attemptTarget, PlayerControl appearanceKiller, PlayerControl appearanceTarget)
    {
        Logger.Info($"Attempt  :{attemptKiller.GetNameWithRole()} => {attemptTarget.GetNameWithRole()}", "CheckMurder");
        if (appearanceKiller != attemptKiller || appearanceTarget != attemptTarget)
            Logger.Info($"Apperance:{appearanceKiller.GetNameWithRole()} => {appearanceTarget.GetNameWithRole()}", "CheckMurder");

        var info = new MurderInfo(attemptKiller, attemptTarget, appearanceKiller, appearanceTarget);

        appearanceKiller.ResetKillCooldown();

        // 無効なキルをブロックする処理 必ず最初に実行する
        if (!CheckMurderPatch.CheckForInvalidMurdering(info))
        {
            return false;
        }

        // [TOH-KR] コンソートの妨害と、追跡者の空振り
        if (!info.IsSuicide && (TownOfHost.Roles.Impostor.Consort.IsBlocked(attemptKiller.PlayerId)
            || (attemptKiller.GetRoleClass() is IKiller { IsKiller: true } && TownOfHost.Roles.Neutral.Pursuer.TryMisfire(attemptKiller))))
        {
            attemptKiller.SetKillCooldown();
            return false;
        }

        var killerRole = attemptKiller.GetRoleClass();
        var targetRole = attemptTarget.GetRoleClass();

        // キラーがキル能力持ちなら
        if (killerRole is IKiller killer)
        {
            if (killer.IsKiller)
            {
                // ターゲットのキルチェック処理実行
                // [TOH-KR] メディックのシールド
                if (!info.IsSuicide && (TownOfHost.Roles.Crewmate.Medic.IsShielded(attemptTarget) || TownOfHost.Roles.Crewmate.Huntsman.IsGuarded(attemptTarget)))
                {
                    attemptKiller.SetKillCooldown();
                    return false;
                }
                if (targetRole != null)
                {
                    if (!targetRole.OnCheckMurderAsTarget(info))
                    {
                        return false;
                    }
                }
            }
            // キラーのキルチェック処理実行
            if (!DoubleTrigger.OnCheckMurderAsKiller(info))
            {
                //ダブルトリガー無効なら通常処理
                killer.OnCheckMurderAsKiller(info);
            }
        }

        //キル可能だった場合のみMurderPlayerに進む
        if (info.CanKill && info.DoKill)
        {
            // [TOH-KR] クルセイダーの返り討ち
            if (!info.IsSuicide && TownOfHost.Roles.Crewmate.Crusader.TryCounter(attemptKiller, attemptTarget)) return false;
            // [TOH-KR] ボディガードの身代わり
            if (TownOfHost.Roles.Crewmate.Bodyguard.TrySacrifice(info)) return false;
            //MurderPlayer用にinfoを保存
            CheckMurderInfos[appearanceKiller.PlayerId] = info;
            appearanceKiller.RpcMurderPlayer(appearanceTarget);
            return true;
        }
        else
        {
            if (!info.CanKill) Logger.Info($"{appearanceTarget.GetNameWithRole()}をキル出来ない。", "CheckMurder");
            if (!info.DoKill) Logger.Info($"{appearanceKiller.GetNameWithRole()}はキルしない。", "CheckMurder");
            return false;
        }
    }
    /// <summary>
    /// MurderPlayer実行後の各役職処理
    /// </summary>
    /// <param name="appearanceKiller">見た目上でキルを行うプレイヤー 可変</param>
    /// <param name="appearanceTarget">見た目上でキルされるプレイヤー 可変</param>
    public static void OnMurderPlayer(PlayerControl appearanceKiller, PlayerControl appearanceTarget)
    {
        TownOfHost.Modules.PhantomButton.OnKill(appearanceKiller);
        // [TOH-KR] 死んでいる人の死体を増やす(オーバーキラー)時は、役職の処理をもう一度しない
        if (PlayerState.GetByPlayerId(appearanceTarget.PlayerId).IsDead) return;
        //MurderInfoの取得
        if (CheckMurderInfos.TryGetValue(appearanceKiller.PlayerId, out var info))
        {
            //参照出来たら削除
            CheckMurderInfos.Remove(appearanceKiller.PlayerId);
        }
        else
        {
            //CheckMurderを経由していない場合はappearanceで処理
            info = new MurderInfo(appearanceKiller, appearanceTarget, appearanceKiller, appearanceTarget);
        }

        (var attemptKiller, var attemptTarget) = info.AttemptTuple;

        Logger.Info($"Real Killer={attemptKiller.GetNameWithRole()}", "MurderPlayer");

        //キラーの処理
        (attemptKiller.GetRoleClass() as IKiller)?.OnMurderPlayerAsKiller(info);

        //ターゲットの処理
        var targetRole = attemptTarget.GetRoleClass();
        if (targetRole != null)
            targetRole.OnMurderPlayerAsTarget(info);

        //その他視点の処理があれば実行
        foreach (var onMurderPlayer in OnMurderPlayerOthers.ToArray())
        {
            onMurderPlayer(info);
        }

        //サブロール処理ができるまではラバーズをここで処理
        FixedUpdatePatch.LoversSuicide(attemptTarget.PlayerId);

        //以降共通処理
        var targetState = PlayerState.GetByPlayerId(attemptTarget.PlayerId);
        if (targetState.DeathReason == CustomDeathReason.etc)
        {
            //死因が設定されていない場合は死亡判定
            targetState.DeathReason = CustomDeathReason.Kill;
        }

        targetState.SetDead();
        attemptTarget.SetRealKiller(attemptKiller, true);
        TownOfHost.Modules.DeathClock.Record(attemptTarget.PlayerId); // [TOH-KR]

        Utils.CountAlivePlayers(true);

        Utils.TargetDies(info);

        Utils.SyncAllSettings();
        Utils.NotifyRoles();
    }
    /// <summary>
    /// その他視点からのMurderPlayer処理
    /// 初期化時にOnMurderPlayerOthers+=で登録
    /// </summary>
    public static HashSet<Action<MurderInfo>> OnMurderPlayerOthers = new();

    public static void OnFixedUpdate(PlayerControl player)
    {
        if (GameStates.IsInTask)
        {
            player.GetRoleClass()?.OnFixedUpdate(player);
            TownOfHost.Roles.AddOns.SnrAddons.OnFixedUpdate(player); // [TOH-KR] 幽霊役職とモディファイア
            //その他視点処理があれば実行
            foreach (var onFixedUpdate in OnFixedUpdateOthers)
            {
                onFixedUpdate(player);
            }
        }
    }
    /// <summary>
    /// タスクターンに常時呼ばれる関数
    /// 他役職への干渉用
    /// Host以外も呼ばれるので注意
    /// 初期化時にOnFixedUpdateOthers+=で登録
    /// </summary>
    public static HashSet<Action<PlayerControl>> OnFixedUpdateOthers = new();

    public static bool OnSabotage(PlayerControl player, SystemTypes systemType)
    {
        bool cancel = false;
        foreach (var roleClass in AllActiveRoles.Values)
        {
            if (!roleClass.OnSabotage(player, systemType))
            {
                cancel = true;
            }
        }
        return !cancel;
    }
    // ==初期化関連処理 ==
    [GameModuleInitializer]
    public static void Initialize()
    {
        AllRolesInfo.Do(kvp => kvp.Value.IsEnable = kvp.Key.IsEnable());
        AllActiveRoles.Clear();
        MarkOthers.Clear();
        LowerOthers.Clear();
        SuffixOthers.Clear();
        CheckMurderInfos.Clear();
        OnMurderPlayerOthers.Clear();
        OnFixedUpdateOthers.Clear();
    }
    public static void CreateInstance()
    {
        foreach (var pc in Main.AllPlayerControls)
        {
            CreateInstance(pc.GetCustomRole(), pc);
        }
    }
    public static void CreateInstance(CustomRoles role, PlayerControl player)
    {
        if (AllRolesInfo.TryGetValue(role, out var roleInfo))
        {
            roleInfo.CreateInstance(player).Add();
        }
        else
        {
            OtherRolesAdd(player);
        }
        if (player.Data.Role.Role == RoleTypes.Shapeshifter)
        {
            Main.CheckShapeshift.TryAdd(player.PlayerId, false);
        }
    }
    public static void OtherRolesAdd(PlayerControl pc)
    {
        foreach (var subRole in pc.GetCustomSubRoles())
        {
            switch (subRole)
            {
                case CustomRoles.Watcher:
                    Watcher.Add(pc.PlayerId);
                    break;
            }
        }
    }
    /// <summary>
    /// 受信したRPCから送信先を読み取ってRoleClassに配信する
    /// </summary>
    /// <param name="reader"></param>
    public static void DispatchRpc(MessageReader reader)
    {
        var playerId = reader.ReadByte();
        GetByPlayerId(playerId)?.ReceiveRPC(reader);
    }
    //NameSystem
    public static HashSet<Func<PlayerControl, PlayerControl, bool, string>> MarkOthers = new();
    public static HashSet<Func<PlayerControl, PlayerControl, bool, bool, string>> LowerOthers = new();
    public static HashSet<Func<PlayerControl, PlayerControl, bool, string>> SuffixOthers = new();
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するMark
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <returns>結合したMark</returns>
    public static string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        var sb = new StringBuilder(100);
        foreach (var marker in MarkOthers)
        {
            sb.Append(marker(seer, seen, isForMeeting));
        }
        return sb.ToString();
    }
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するLowerText
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <param name="isForHud">ModでHudとして表示する場合</param>
    /// <returns>結合したLowerText</returns>
    public static string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var sb = new StringBuilder(100);
        foreach (var lower in LowerOthers)
        {
            sb.Append(lower(seer, seen, isForMeeting, isForHud));
        }
        return sb.ToString();
    }
    /// <summary>
    /// seer,seenが役職であるかに関わらず発動するSuffix
    /// 登録されたすべてを結合する。
    /// </summary>
    /// <param name="seer">見る側</param>
    /// <param name="seen">見られる側</param>
    /// <param name="isForMeeting">会議中フラグ</param>
    /// <returns>結合したSuffix</returns>
    public static string GetSuffixOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        var sb = new StringBuilder(100);
        foreach (var suffix in SuffixOthers)
        {
            sb.Append(suffix(seer, seen, isForMeeting));
        }
        return sb.ToString();
    }
    /// <summary>
    /// オブジェクトの破棄
    /// </summary>
    public static void Dispose()
    {
        Logger.Info($"Dispose ActiveRoles", "CustomRoleManager");
        MarkOthers.Clear();
        LowerOthers.Clear();
        SuffixOthers.Clear();
        CheckMurderInfos.Clear();
        OnMurderPlayerOthers.Clear();
        OnFixedUpdateOthers.Clear();

        AllActiveRoles.Values.ToArray().Do(roleClass => roleClass.Dispose());
    }
}
public class MurderInfo
{
    /// <summary>実際にキルを行ったプレイヤー 不変</summary>
    public PlayerControl AttemptKiller { get; }
    /// <summary>Killerが実際にキルを行おうとしたプレイヤー 不変</summary>
    public PlayerControl AttemptTarget { get; }
    /// <summary>見た目上でキルを行うプレイヤー 可変</summary>
    public PlayerControl AppearanceKiller { get; set; }
    /// <summary>見た目上でキルされるプレイヤー 可変</summary>
    public PlayerControl AppearanceTarget { get; set; }

    /// <summary>
    /// targetがキル出来るか
    /// </summary>
    public bool CanKill = true;
    /// <summary>
    /// Killerが実際にキルするか
    /// </summary>
    public bool DoKill = true;
    /// <summary>
    ///転落死など事故の場合(キラー不在)
    /// </summary>
    public bool IsAccident = false;

    // 分解用 (killer, target) = info.AttemptTuple; のような記述でkillerとtargetをまとめて取り出せる
    public (PlayerControl killer, PlayerControl target) AttemptTuple => (AttemptKiller, AttemptTarget);
    public (PlayerControl killer, PlayerControl target) AppearanceTuple => (AppearanceKiller, AppearanceTarget);
    /// <summary>
    /// 本来の自殺
    /// </summary>
    public bool IsSuicide => AttemptKiller.PlayerId == AttemptTarget.PlayerId;
    /// <summary>
    /// 遠距離キル代わりの疑似自殺
    /// </summary>
    public bool IsFakeSuicide => AppearanceKiller.PlayerId == AppearanceTarget.PlayerId;
    public MurderInfo(PlayerControl attemptKiller, PlayerControl attemptTarget, PlayerControl appearanceKiller, PlayerControl appearancetarget)
    {
        AttemptKiller = attemptKiller;
        AttemptTarget = attemptTarget;
        AppearanceKiller = appearanceKiller;
        AppearanceTarget = appearancetarget;
    }
}

public enum CustomRoles
{
    //Default
    Crewmate = 0,
    //Impostor(Vanilla)
    Impostor,
    Shapeshifter,
    Phantom,
    Viper,
    //Impostor
    BountyHunter,
    FireWorks,
    Mafia,
    SerialKiller,
    ShapeMaster,
    Sniper,
    Vampire,
    Witch,
    Warlock,
    Mare,
    Penguin,
    Puppeteer,
    TimeThief,
    EvilTracker,
    Stealth,
    NekoKabocha,
    EvilHacker,
    Insider,
    Lurker,
    Hyena,
    LoneWolf,
    Binder,
    Silencer,
    EvilButtoner,
    EvilScientist,
    EvilGuesser,
    Bomber,
    Camouflager,
    Samurai, // [TOH-KR] 侍
    WaveCannon, // [TOH-KR] 波動砲
    EvilNekomata, // [TOH-KR]
    EvilGambler, // [TOH-KR]
    DoubleKiller, // [TOH-KR]
    EvilSpeedBooster, // [TOH-KR]
    Robber, // [TOH-KR]
    Cleaner, // [TOH-KR]
    CursedWolf, // [TOH-KR]
    TimeBomber, // [TOH-KR]
    Scavenger, // [TOH-KR]
    QuickKiller, // [TOH-KR]
    Limiter, // [TOH-KR]
    Notifier, // [TOH-KR]
    Ballooner, // [TOH-KR]
    Miner, // [TOH-KR]
    Escapist, // [TOH-KR]
    Kamikaze, // [TOH-KR]
    Mercenary, // [TOH-KR]
    Swiftclaw, // [TOH-KR]
    Twister, // [TOH-KR]
    Kidnapper, // [TOH-KR]
    Consort, // [TOH-KR]
    Greedy, // [TOH-KR]
    Arrogance, // [TOH-KR]
    Disperser, // [TOH-KR]
    Echo, // [TOH-KR]
    Freezer, // [TOH-KR]
    Inhibitor, // [TOH-KR]
    Saboteur, // [TOH-KR]
    Nemesis, // [TOH-KR]
    KillingMachine, // [TOH-KR]
    Vindicator, // [TOH-KR]
    Zombie, // [TOH-KR]
    Consigliere, // [TOH-KR]
    AlphaWolf, // [TOH-KR]
    Kagefumi, // [TOH-KR] オリジナル
    Parasite, // [TOH-KR] 乗っ取り
    Engraver, // [TOH-KR] 乗っ取り
    Mastermind, // [TOH-KR] 乗っ取り
    Shinobi, // [TOH-KR] 乗っ取り
    Squatter, // [TOH-KR] 乗っ取り
    Nimrod, // [TOH-KR]
    Jailor, // [TOH-KR]
    Landmine, // [TOH-KR]
    Magnet, // [TOH-KR]
    Shifter, // [TOH-KR]
    Survivor, // [TOH-KR]
    Framer, // [TOH-KR]
    Transposer, // [TOH-KR]
    YinYanger, // [TOH-KR]
    Gatekeeper, // [TOH-KR]
    Deathpact, // [TOH-KR]
    Babel, // [TOH-KR]
    RocketLauncher, // [TOH-KR]
    SideKiller, // [TOH-KR]
    Ruler, // [TOH-KR]
    ShiftActor, // [TOH-KR]
    Doppelganger, // [TOH-KR]
    EvilSeer, // [TOH-KR]
    EvilMoving, // [TOH-KR]
    EvilDoorr, // [TOH-KR]
    Matryoshka, // [TOH-KR]
    Magaziner, // [TOH-KR]
    OverKiller, // [TOH-KR]
    Pusher, // [TOH-KR]
    Rocket, // [TOH-KR]
    Kunoichi, // [TOH-KR]
    TriggerHappy, // [TOH-KR]
    Banshee, // [TOH-KR]
    Conjurer, // [TOH-KR]
    DimensionWalker, // [TOH-KR]
    Eraser, // [TOH-KR]
    Ninja, // [TOH-KR]
    YoYo, // [TOH-KR]
    DarkKiller, // [TOH-KR]
    SelfBomber, // [TOH-KR]
    Slugger, // [TOH-KR]
    Teleporter, // [TOH-KR]
    SuicideWisher, // [TOH-KR]
    Finder, // [TOH-KR]
    //Madmate
    MadGuardian,
    Madmate,
    MadSnitch,
    SKMadmate,
    MadStar,
    Fanatic, // [TOH-KR]
    BlackCat, // [TOH-KR]
    VampireDependent, // [TOH-KR]
    BlackSanta, // [TOH-KR]
    MadRaccoon, // [TOH-KR]
    MadKiller, // [TOH-KR]
    Worshiper, // [TOH-KR]
    MadJester, // [TOH-KR]
    //Crewmate(Vanilla)
    Engineer,
    GuardianAngel,
    Scientist,
    Tracker,
    Noisemaker,
    Detective,
    //Crewmate
    Bait,
    Lighter,
    Mayor,
    SabotageMaster,
    Sheriff,
    Snitch,
    SpeedBooster,
    Trapper,
    Dictator,
    Doctor,
    Seer,
    TimeManager,
    Star,
    Witness,
    Paramedic,
    Recorder,
    Pedometer,
    ReverseTracer,
    NiceButtoner,
    Photographer,
    Lighthouse,
    NiceScientist,
    NiceGuesser,
    MeetingSheriff,
    RemoteSheriff,
    Swapper,
    Balance,
    Veteran,
    Medium,
    Collector,
    Postman,
    Transporter,
    NiceNekomata, // [TOH-KR]
    Chief, // [TOH-KR]
    Bakery, // [TOH-KR]
    NiceTeleporter, // [TOH-KR]
    Clergy, // [TOH-KR]
    Stuntman, // [TOH-KR]
    PoliceSurgeon, // [TOH-KR]
    DyingMessenger, // [TOH-KR]
    Coroner,
    GuardMaster, // [TOH-KR]
    Inspector, // [TOH-KR]
    Efficient, // [TOH-KR]
    WhiteHacker, // [TOH-KR]
    Detector, // [TOH-KR]
    TaskManager, // [TOH-KR] // [TOH-KR]
    Hunter, // [TOH-KR]
    SillySheriff, // [TOH-KR]
    SeeingOff, // [TOH-KR]
    Chairman, // [TOH-KR]
    Walker, // [TOH-KR]
    Snowman, // [TOH-KR]
    King, // [TOH-KR]
    Observer, // [TOH-KR]
    Bodyguard, // [TOH-KR]
    Medic, // [TOH-KR]
    Monarch, // [TOH-KR]
    Demolitionist, // [TOH-KR]
    Oracle, // [TOH-KR]
    Express, // [TOH-KR]
    Nightmare, // [TOH-KR]
    Convener, // [TOH-KR]
    Safeguard, // [TOH-KR]
    Guardian, // [TOH-KR]
    Transmitter, // [TOH-KR]
    Autocrat, // [TOH-KR]
    Electric, // [TOH-KR]
    Rabbit, // [TOH-KR]
    Insight, // [TOH-KR]
    Marshall, // [TOH-KR]
    FortuneTeller, // [TOH-KR]
    Huntsman, // [TOH-KR]
    Mason, // [TOH-KR]
    Elder, // [TOH-KR]
    Cursed, // [TOH-KR]
    Wolfish, // [TOH-KR]
    Moving, // [TOH-KR]
    Doorr, // [TOH-KR]
    ToiletFan, // [TOH-KR]
    Pteranodon, // [TOH-KR]
    VentTrapper, // [TOH-KR]
    SilverBullet, // [TOH-KR]
    Santa, // [TOH-KR]
    SatsumaAndImo, // [TOH-KR]
    BestFalseCharge, // [TOH-KR]
    Datahacker, // [TOH-KR]
    TimeMaster, // [TOH-KR]
    Hacker, // [TOH-KR]
    Portalmaker, // [TOH-KR]
    SecurityGuard, // [TOH-KR]
    RepairEngineer, // [TOH-KR]
    Spy, // [TOH-KR]
    Sprinter, // [TOH-KR]
    Squid, // [TOH-KR]
    Technician, // [TOH-KR]
    WiseMan, // [TOH-KR]
    ElectionCommissioner, // [TOH-KR]
    HomeSecurityGuard, // [TOH-KR]
    Psychometrist, // [TOH-KR]
    Clairvoyant, // [TOH-KR]
    Perceiver, // [TOH-KR]
    Pacifist, // [TOH-KR]
    Mole, // [TOH-KR]
    Vigilante, // [TOH-KR]
    Crusader, // [TOH-KR]
    Deputy, // [TOH-KR]
    //Neutral
    Arsonist,
    Egoist,
    Jester,
    Vulture,
    Amnesiac,
    Gambler,
    Pelican,
    Opportunist,
    PlagueDoctor,
    SchrodingerCat,
    Terrorist,
    Executioner,
    Jackal,
    JackalWaveCannon, // [TOH-KR] ジャッカル波動砲
    JackalStar,
    Bookmaker,
    DarkUdon,
    God, // [TOH-KR]
    Tuna, // [TOH-KR]
    Cupid, // [TOH-KR]
    Hitman, // [TOH-KR]
    Avenger, // [TOH-KR]
    Moira, // [TOH-KR]
    Fox, // [TOH-KR]
    Immoralist, // [TOH-KR]
    Workaholic, // [TOH-KR]
    Duelist, // [TOH-KR]
    Totocalcio, // [TOH-KR]
    Lawyer, // [TOH-KR]
    Specter, // [TOH-KR]
    Juggernaut, // [TOH-KR]
    Pursuer, // [TOH-KR]
    Maverick, // [TOH-KR]
    BloodKnight, // [TOH-KR]
    Werewolf, // [TOH-KR]
    Poisoner, // [TOH-KR]
    Vector, // [TOH-KR]
    ShermansServant, // [TOH-KR]
    SidekickWaveCannon, // [TOH-KR]
    JackalFriends, // [TOH-KR]
    Sidekick, // [TOH-KR]
    PavlovsOwner, // [TOH-KR]
    PavlovsDog, // [TOH-KR]
    LoversBreaker, // [TOH-KR]
    Sauner, // [TOH-KR]
    Thief, // [TOH-KR]
    Akujo, // [TOH-KR]
    Truelover, // [TOH-KR]
    ThreeLittlePigs, // [TOH-KR]
    Spelunker, // [TOH-KR]
    FalseCharges, // [TOH-KR]
    OrientalShaman, // [TOH-KR]
    Safecracker, // [TOH-KR]
    PartTimer, // [TOH-KR]
    Reloader, // [TOH-KR]
    TeleportKiller, // [TOH-KR]
    EvilDiviner, // [TOH-KR]
    StrayWolf, // [TOH-KR]
    Chaser, // [TOH-KR]
    Charger, // [TOH-KR]
    Escalationer, // [TOH-KR]
    AntiAdminer, // [TOH-KR]
    Turncoat, // [TOH-KR]
    Madonna, // [TOH-KR]
    Chef, // [TOH-KR]
    GrimReaper, // [TOH-KR]
    Strawdoll, // [TOH-KR]
    Pirate, // [TOH-KR]
    LoveCutter, // [TOH-KR]
    Ogre, // [TOH-KR]
    //HideAndSeek
    HASFox,
    HASTroll,
    //GM
    GM,
    // Sub-roll after 500
    NotAssigned = 500,
    LastImpostor,
    Lovers,
    Watcher,
    Workhorse,
    ModifierHauntedWolf, // [TOH-KR]
    ModifierSpelunker, // [TOH-KR]
    ModifierGuesser, // [TOH-KR]
    Cantera, // [TOH-KR]
    GhostMechanic, // [TOH-KR]
    Mirage, // [TOH-KR]
    Revenant, // [TOH-KR]
}
public enum CustomRoleTypes
{
    Crewmate,
    Impostor,
    Neutral,
    Madmate
}
public enum HasTask
{
    True,
    False,
    ForRecompute
}