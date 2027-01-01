using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Hazel;
using UnityEngine;

using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using TownOfHost.Roles.Neutral;

namespace TownOfHost
{
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    class GameEndChecker
    {
        private static GameEndPredicate predicate;
        public static bool Prefix()
        {
            if (!AmongUsClient.Instance.AmHost) return true;

            //ゲーム終了判定済みなら中断
            if (predicate == null) return false;

            // [TOH-KR] 開始直後の役職表示が終わるまでは、試合を終わらせない
            if (StartReveal.Holding) return false;

            //ゲーム終了しないモードで廃村以外の場合は中断
            if (Options.NoGameEnd.GetBool() && CustomWinnerHolder.WinnerTeam != CustomWinner.Draw) return false;

            //廃村用に初期値を設定
            var reason = GameOverReason.ImpostorsByKill;

            //ゲーム終了判定
            predicate.CheckForEndGame(out reason);

            //ゲーム終了時
            if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default)
            {
                //カモフラージュ強制解除
                Main.AllPlayerControls.Do(pc => Camouflage.RpcSetSkin(pc, ForceRevert: true, RevertToDefault: true));

                switch (CustomWinnerHolder.WinnerTeam)
                {
                    case CustomWinner.Crewmate:
                        Main.AllPlayerControls
                            .Where(pc => pc.Is(CustomRoleTypes.Crewmate) && !pc.Is(CustomRoles.Lovers))
                            .Do(pc => CustomWinnerHolder.WinnerIds.Add(pc.PlayerId));
                        break;
                    case CustomWinner.Impostor:
                        if (Egoist.CheckWin()) break;

                        Main.AllPlayerControls
                            .Where(pc => (pc.Is(CustomRoleTypes.Impostor) || pc.Is(CustomRoleTypes.Madmate)) && !pc.Is(CustomRoles.Lovers))
                            .Do(pc => CustomWinnerHolder.WinnerIds.Add(pc.PlayerId));
                        break;
                    case CustomWinner.Jackal:
                        JackalStar.AddWinnersOnJackalWin();
                        // [TOH-KR] サイドキックとジャッカルフレンズ(タスク勝利などの経路でも一緒に勝つ)
                        Main.AllPlayerControls.Where(pc => pc.Is(CustomRoles.Sidekick) || pc.Is(CustomRoles.JackalFriends) || pc.Is(CustomRoles.SidekickWaveCannon))
                            .Do(pc => CustomWinnerHolder.WinnerIds.Add(pc.PlayerId));
                        break;
                }
                if (CustomWinnerHolder.WinnerTeam is not CustomWinner.Draw and not CustomWinner.None)
                {
                    // [TOH-KR] パブロフの飼い主は犬と一緒に勝つ。さつまいもは今の陣営で勝ち負けが決まる
                    foreach (var pc in Main.AllPlayerControls)
                    {
                        if (CustomWinnerHolder.WinnerTeam == CustomWinner.PavlovsDog && pc.Is(CustomRoles.PavlovsOwner))
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                        if (pc.GetRoleClass() is Roles.Crewmate.SatsumaAndImo { IsMad: true })
                        {
                            if (CustomWinnerHolder.WinnerTeam == CustomWinner.Impostor) CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            else CustomWinnerHolder.WinnerIds.Remove(pc.PlayerId);
                        }
                    }
                    if (Main.LoversPlayers.Count > 0 && Main.LoversPlayers.ToArray().All(p => p.IsAlive()) && !reason.Equals(GameOverReason.CrewmatesByTask))
                    {
                        CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Lovers);
                        Main.AllPlayerControls
                            .Where(p => p.Is(CustomRoles.Lovers) && p.IsAlive())
                            .Do(p => CustomWinnerHolder.WinnerIds.Add(p.PlayerId));
                    }
                    // [TOH-KR] 寄生者は、ほかの乗っ取りで勝者が変わる前に調べる
                    var parasites = Main.AllPlayerControls.Where(p => p.GetRoleClass() is Roles.Neutral.Parasite parasite && parasite.CanSteal()).Select(p => p.PlayerId).ToArray();
                    // [TOH-KR] マグロの単独勝利(設定が ON の時)
                    foreach (var pc in Main.AllPlayerControls)
                    {
                        if (pc.GetRoleClass() is Roles.Neutral.Tuna tuna && tuna.IsSoloWinner())
                        {
                            if (CustomWinnerHolder.WinnerTeam != CustomWinner.Tuna)
                                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Tuna);
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                        }
                    }
                    // [TOH-KR] 神は生き残っていれば勝利を横取りする
                    foreach (var pc in Main.AllPlayerControls)
                    {
                        if (pc.GetRoleClass() is Roles.Neutral.God god && god.CanSteal())
                        {
                            if (CustomWinnerHolder.WinnerTeam != CustomWinner.God)
                                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.God);
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                        }
                    }
                    // [TOH-KR] アベンジャー・モイラ・妖狐の横取り(後のものほど強い)
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Avenger avenger && avenger.CanSteal())
                            Steal(CustomWinner.Avenger, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Moira moira && moira.CanSteal())
                            Steal(CustomWinner.Moira, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Fox fox && fox.CanSteal())
                        {
                            Steal(CustomWinner.Fox, pc.PlayerId);
                            foreach (var friend in Main.AllPlayerControls)
                                if (friend.Is(CustomRoles.Immoralist)) CustomWinnerHolder.WinnerIds.Add(friend.PlayerId);
                        }
                    // [TOH-KR] 陰陽師・スペランカー・三匹の子豚の横取り
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.OrientalShaman shaman && shaman.CanSteal())
                            Steal(CustomWinner.OrientalShaman, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Spelunker spelunker && spelunker.CanSteal())
                            Steal(CustomWinner.Spelunker, pc.PlayerId);
                    if (Roles.Neutral.ThreeLittlePigs.CanSteal())
                        foreach (var pc in Main.AllPlayerControls)
                            if (pc.Is(CustomRoles.ThreeLittlePigs)) Steal(CustomWinner.ThreeLittlePigs, pc.PlayerId);
                    // [TOH-KR] 悪女は本命と一緒に横取り
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Akujo akujo && akujo.CanSteal())
                        {
                            Steal(CustomWinner.Akujo, pc.PlayerId);
                            CustomWinnerHolder.WinnerIds.Add(akujo.HonmeiId);
                        }
                    // [TOH-KR] 寄生者・刻印者・黒幕・忍び・居座り屋の乗っ取り(後のものほど強い)
                    foreach (var id in parasites) Steal(CustomWinner.Parasite, id);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Engraver engraver && engraver.CanSteal())
                            Steal(CustomWinner.Engraver, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Mastermind mastermind && mastermind.CanSteal())
                            Steal(CustomWinner.Mastermind, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Shinobi shinobi && shinobi.CanSteal())
                            Steal(CustomWinner.Shinobi, pc.PlayerId);
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Squatter squatter && squatter.CanSteal())
                            Steal(CustomWinner.Squatter, pc.PlayerId);
                    // [TOH-KR] 式神は陰陽師と一緒に勝つ
                    if (CustomWinnerHolder.WinnerTeam == CustomWinner.OrientalShaman)
                        foreach (var pc in Main.AllPlayerControls)
                            if (pc.Is(CustomRoles.ShermansServant)) CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                    //追加勝利陣営
                    foreach (var pc in Main.AllPlayerControls)
                    {
                        if (pc.GetRoleClass() is IAdditionalWinner additionalWinner)
                        {
                            var winnerRole = pc.GetCustomRole();
                            if (additionalWinner.CheckWin(ref winnerRole))
                            {
                                CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                                CustomWinnerHolder.AdditionalWinnerRoles.Add(winnerRole);
                            }
                        }
                    }
                    // [TOH-KR] 弁護士は、ほかの勝者が決まってから判定する
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Lawyer lawyer && lawyer.IsCaseWon())
                        {
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.Lawyer);
                        }
                    // [TOH-KR] フリーターは、ほかの勝者が決まってから判定する
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.PartTimer partTimer && partTimer.IsEmployerWon())
                        {
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.PartTimer);
                        }
                    // [TOH-KR] 盗賊は、ほかの勝者が決まってから判定する
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Thief thief && thief.IsStolenWon())
                        {
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.Thief);
                        }
                    // [TOH-KR] 裏切り者は、ほかの勝者が決まってから判定する
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Turncoat turncoat && turncoat.IsBetrayalWon())
                        {
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.Turncoat);
                        }
                    // [TOH-KR] 海賊の一味は、海賊と一緒に勝つ
                    if (CustomWinnerHolder.WinnerTeam == CustomWinner.Pirate)
                        foreach (var pc in Main.AllPlayerControls)
                            if (pc.GetRoleClass() is Roles.Neutral.Pirate pirate && pirate.GangId != byte.MaxValue)
                                CustomWinnerHolder.WinnerIds.Add(pirate.GangId);
                    // [TOH-KR] トトカルチョは、ほかの勝者が決まってから判定する
                    foreach (var pc in Main.AllPlayerControls)
                        if (pc.GetRoleClass() is Roles.Neutral.Totocalcio toto && toto.IsBetWon())
                        {
                            CustomWinnerHolder.WinnerIds.Add(pc.PlayerId);
                            CustomWinnerHolder.AdditionalWinnerRoles.Add(CustomRoles.Totocalcio);
                        }
                }
                ShipStatus.Instance.enabled = false;
                StartEndGame(reason);
                predicate = null;
            }
            return false;
        }
        private static void Steal(CustomWinner team, byte playerId)
        {
            if (CustomWinnerHolder.WinnerTeam != team) CustomWinnerHolder.ResetAndSetWinner(team);
            CustomWinnerHolder.WinnerIds.Add(playerId);
        }
        public static void StartEndGame(GameOverReason reason)
        {
            AmongUsClient.Instance.StartCoroutine(CoEndGame(AmongUsClient.Instance, reason).WrapToIl2Cpp());
        }
        private static IEnumerator CoEndGame(AmongUsClient self, GameOverReason reason)
        {
            // サーバー側のパケットサイズ制限によりCustomRpcSenderが利用できないため，遅延を挟むことで順番の整合性を保つ．

            // バニラ画面でのアウトロを正しくするためのゴーストロール化
            List<byte> ReviveRequiredPlayerIds = new();
            var winner = CustomWinnerHolder.WinnerTeam;
            foreach (var pc in Main.AllPlayerControls)
            {
                if (winner == CustomWinner.Draw)
                {
                    SetGhostRole(ToGhostImpostor: true);
                    continue;
                }
                bool canWin = CustomWinnerHolder.WinnerIds.Contains(pc.PlayerId) ||
                        CustomWinnerHolder.WinnerRoles.Contains(pc.GetCustomRole());
                bool isCrewmateWin = reason.Equals(GameOverReason.CrewmatesByVote) || reason.Equals(GameOverReason.CrewmatesByTask);
                SetGhostRole(ToGhostImpostor: canWin ^ isCrewmateWin);

                void SetGhostRole(bool ToGhostImpostor)
                {
                    var isDead = pc.Data.IsDead;
                    if (!isDead) ReviveRequiredPlayerIds.Add(pc.PlayerId);
                    if (ToGhostImpostor)
                    {
                        Logger.Info($"{pc.GetNameWithRole()}: ImpostorGhostに変更", "ResetRoleAndEndGame");
                        pc.RpcSetRole(RoleTypes.ImpostorGhost);
                    }
                    else
                    {
                        Logger.Info($"{pc.GetNameWithRole()}: CrewmateGhostに変更", "ResetRoleAndEndGame");
                        pc.RpcSetRole(RoleTypes.CrewmateGhost);
                    }
                    // 蘇生までの遅延の間にオートミュートをかけられないように元に戻しておく
                    pc.Data.IsDead = isDead;
                }
            }

            // CustomWinnerHolderの情報の同期
            var winnerWriter = self.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.EndGame, SendOption.Reliable);
            CustomWinnerHolder.WriteTo(winnerWriter);
            self.FinishRpcImmediately(winnerWriter);

            // 蘇生を確実にゴーストロール設定の後に届けるための遅延
            yield return new WaitForSeconds(EndGameDelay);

            if (ReviveRequiredPlayerIds.Count > 0)
            {
                // 蘇生 パケットが膨れ上がって死ぬのを防ぐため，1送信につき1人ずつ蘇生する
                for (int i = 0; i < ReviveRequiredPlayerIds.Count; i++)
                {
                    var playerId = ReviveRequiredPlayerIds[i];
                    var playerInfo = GameData.Instance.GetPlayerById(playerId);
                    // 蘇生
                    playerInfo.IsDead = false;
                    // 送信
                    playerInfo.MarkDirty();
                    AmongUsClient.Instance.SendAllStreamedObjects();
                }
                // ゲーム終了を確実に最後に届けるための遅延
                yield return new WaitForSeconds(EndGameDelay);
            }

            // ゲーム終了
            GameManager.Instance.RpcEndGame(reason, false);
        }
        private const float EndGameDelay = 0.2f;

        public static void SetPredicateToNormal() => predicate = new NormalGameEndPredicate();
        public static void SetPredicateToHideAndSeek() => predicate = new HideAndSeekGameEndPredicate();

        // ===== ゲーム終了条件 =====
        // 通常ゲーム用
        class NormalGameEndPredicate : GameEndPredicate
        {
            public override bool CheckForEndGame(out GameOverReason reason)
            {
                reason = GameOverReason.ImpostorsByKill;
                if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default) return false;
                if (CheckGameEndByLivingPlayers(out reason)) return true;
                if (CheckGameEndByTask(out reason)) return true;
                if (CheckGameEndBySabotage(out reason)) return true;

                return false;
            }

            public bool CheckGameEndByLivingPlayers(out GameOverReason reason)
            {
                reason = GameOverReason.ImpostorsByKill;

                int Imp = Utils.AlivePlayersCount(CountTypes.Impostor);
                int Jackal = Utils.AlivePlayersCount(CountTypes.Jackal);
                int Crew = Utils.AlivePlayersCount(CountTypes.Crew);
                int Pelican = Utils.AlivePlayersCount(CountTypes.Pelican); // [TOH-KR]
                // [TOH-KR] 単独で勝つ殺人者の生存人数(生きている陣営が 1 つだけの時に勝てる)
                var solos = new[]
                {
                    (CountTypes.Juggernaut, CustomWinner.Juggernaut, CustomRoles.Juggernaut),
                    (CountTypes.BloodKnight, CustomWinner.BloodKnight, CustomRoles.BloodKnight),
                    (CountTypes.Werewolf, CustomWinner.Werewolf, CustomRoles.Werewolf),
                    (CountTypes.Poisoner, CustomWinner.Poisoner, CustomRoles.Poisoner),
                    (CountTypes.Pavlov, CustomWinner.PavlovsDog, CustomRoles.PavlovsDog),
                    (CountTypes.GrimReaper, CustomWinner.GrimReaper, CustomRoles.GrimReaper),
                    (CountTypes.Pirate, CustomWinner.Pirate, CustomRoles.Pirate),
                }.Select(x => (count: Utils.AlivePlayersCount(x.Item1), winner: x.Item2, role: x.Item3)).Where(x => x.count > 0).ToArray();
                int Solo = solos.Sum(x => x.count);

                if (Imp == 0 && Crew == 0 && Jackal == 0 && Pelican == 0 && Solo == 0) //全滅
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.None);
                }
                else if (Main.AllAlivePlayerControls.All(p => p.Is(CustomRoles.Lovers))) //ラバーズ勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Lovers);
                }
                else if (Jackal == 0 && Pelican == 0 && Solo == 0 && Crew <= Imp) //インポスター勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Impostor);
                }
                else if (Imp == 0 && Pelican == 0 && Solo == 0 && Crew <= Jackal) //ジャッカル勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Jackal);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jackal);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalWaveCannon); // [TOH-KR]
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Sidekick);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalFriends);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.SidekickWaveCannon);
                }
                else if (Imp == 0 && Jackal == 0 && Solo == 0 && Crew <= Pelican) //ペリカン勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Pelican);
                    CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Pelican);
                }
                else if (Imp == 0 && Jackal == 0 && Pelican == 0 && solos.Length == 1 && Crew <= Solo) // [TOH-KR] 単独の殺人者の勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(solos[0].winner);
                    CustomWinnerHolder.WinnerRoles.Add(solos[0].role);
                }
                else if (Jackal == 0 && Imp == 0 && Pelican == 0 && Solo == 0) //クルー勝利
                {
                    reason = GameOverReason.CrewmatesByVote;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Crewmate);
                }
                else return false; //勝利条件未達成

                return true;
            }
        }

        // HideAndSeek用
        class HideAndSeekGameEndPredicate : GameEndPredicate
        {
            public override bool CheckForEndGame(out GameOverReason reason)
            {
                reason = GameOverReason.ImpostorsByKill;
                if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default) return false;

                if (CheckGameEndByLivingPlayers(out reason)) return true;
                if (CheckGameEndByTask(out reason)) return true;

                return false;
            }

            public bool CheckGameEndByLivingPlayers(out GameOverReason reason)
            {
                reason = GameOverReason.ImpostorsByKill;

                int Imp = Utils.AlivePlayersCount(CountTypes.Impostor);
                int Crew = Utils.AlivePlayersCount(CountTypes.Crew);

                if (Imp == 0 && Crew == 0) //全滅
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.None);
                }
                else if (Crew <= 0) //インポスター勝利
                {
                    reason = GameOverReason.ImpostorsByKill;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Impostor);
                }
                else if (Imp == 0) //クルー勝利(インポスター切断など)
                {
                    reason = GameOverReason.CrewmatesByVote;
                    CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Crewmate);
                }
                else return false; //勝利条件未達成

                return true;
            }
        }
    }

    public abstract class GameEndPredicate
    {
        /// <summary>ゲームの終了条件をチェックし、CustomWinnerHolderに値を格納します。</summary>
        /// <params name="reason">バニラのゲーム終了処理に使用するGameOverReason</params>
        /// <returns>ゲーム終了の条件を満たしているかどうか</returns>
        public abstract bool CheckForEndGame(out GameOverReason reason);

        /// <summary>GameData.TotalTasksとCompletedTasksをもとにタスク勝利が可能かを判定します。</summary>
        public virtual bool CheckGameEndByTask(out GameOverReason reason)
        {
            reason = GameOverReason.ImpostorsByKill;
            if (Options.DisableTaskWin.GetBool() || TaskState.InitialTotalTasks == 0) return false;

            if (GameData.Instance.TotalTasks <= GameData.Instance.CompletedTasks)
            {
                reason = GameOverReason.CrewmatesByTask;
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Crewmate);
                return true;
            }
            return false;
        }
        /// <summary>ShipStatus.Systems内の要素をもとにサボタージュ勝利が可能かを判定します。</summary>
        public virtual bool CheckGameEndBySabotage(out GameOverReason reason)
        {
            reason = GameOverReason.ImpostorsByKill;
            if (ShipStatus.Instance.Systems == null) return false;

            // TryGetValueは使用不可
            var systems = ShipStatus.Instance.Systems;
            LifeSuppSystemType LifeSupp;
            if (systems.ContainsKey(SystemTypes.LifeSupp) && // サボタージュ存在確認
                (LifeSupp = systems[SystemTypes.LifeSupp].TryCast<LifeSuppSystemType>()) != null && // キャスト可能確認
                LifeSupp.Countdown < 0f) // タイムアップ確認
            {
                // 酸素サボタージュ
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Impostor);
                reason = GameOverReason.ImpostorsBySabotage;
                LifeSupp.Countdown = 10000f;
                return true;
            }

            ISystemType sys = null;
            if (systems.ContainsKey(SystemTypes.Reactor)) sys = systems[SystemTypes.Reactor];
            else if (systems.ContainsKey(SystemTypes.Laboratory)) sys = systems[SystemTypes.Laboratory];
            else if (systems.ContainsKey(SystemTypes.HeliSabotage)) sys = systems[SystemTypes.HeliSabotage];

            ICriticalSabotage critical;
            if (sys != null && // サボタージュ存在確認
                (critical = sys.TryCast<ICriticalSabotage>()) != null && // キャスト可能確認
                critical.Countdown < 0f) // タイムアップ確認
            {
                // リアクターサボタージュ
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Impostor);
                reason = GameOverReason.ImpostorsBySabotage;
                critical.ClearSabotage();
                return true;
            }

            return false;
        }
    }
}