using System;
using HarmonyLib;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost
{
    [HarmonyPatch(typeof(MainMenuManager))]
    public class MainMenuManagerPatch
    {
        private static SimpleButton discordButton;
        public static SimpleButton UpdateButton { get; private set; }
        private static SimpleButton gitHubButton;

        [HarmonyPatch(nameof(MainMenuManager.Start)), HarmonyPostfix, HarmonyPriority(Priority.Normal)]
        public static void StartPostfix(MainMenuManager __instance)
        {
            SimpleButton.SetBase(__instance.quitButton);
            //Discordボタンを生成
            if (SimpleButton.IsNullOrDestroyed(discordButton))
            {
                discordButton = CreateButton(
                    "DiscordButton",
                    new(-1.2f, -1.05f, 0f),
                    new(88, 101, 242, byte.MaxValue),
                    new(148, 161, byte.MaxValue, byte.MaxValue),
                    () => Application.OpenURL(Main.DiscordInviteUrl),
                    "Discord",
                    isActive: Main.ShowDiscordButton);
            }

            // GitHubボタンを生成
            if (SimpleButton.IsNullOrDestroyed(gitHubButton))
            {
                gitHubButton = CreateButton(
                    "GitHubButton",
                    // Discordボタンを出さないときは中央に置く
                    new(Main.ShowDiscordButton ? 1.2f : 0f, -1.05f, 0f),
                    new(255, 140, 0, byte.MaxValue),
                    new(255, 180, 80, byte.MaxValue),
                    () => Application.OpenURL("https://github.com/tukasa0001/TownOfHost"),
                    "GitHub(フォーク元)",
                    new(2.6f, 0.55f));
            }

            //Updateボタンを生成
            if (SimpleButton.IsNullOrDestroyed(UpdateButton))
            {
                UpdateButton = CreateButton(
                    "UpdateButton",
                    new(0f, -1.75f, 0f),
                    new(0, 202, 255, byte.MaxValue),
                    new(60, 255, 255, byte.MaxValue),
                    () =>
                    {
                        UpdateButton.Button.gameObject.SetActive(false);
                        ModUpdater.StartUpdate(ModUpdater.downloadUrl);
                    },
                    $"{Translator.GetString("updateButton")}\n{ModUpdater.latestTitle}",
                    new(2.5f, 1f),
                    isActive: false);
            }

#if RELEASE
            // フリープレイの無効化
            var howToPlayButton = __instance.howToPlayButton;
            var freeplayButton = howToPlayButton.transform.parent.Find("FreePlayButton");
            if (freeplayButton != null)
            {
                freeplayButton.gameObject.SetActive(false);
            }
            // フリープレイが消えるのでHowToPlayをセンタリング
            howToPlayButton.transform.SetLocalX(0);
#endif
        }

        /// <summary>TOHロゴの子としてボタンを生成</summary>
        /// <param name="name">オブジェクト名</param>
        /// <param name="normalColor">普段のボタンの色</param>
        /// <param name="hoverColor">マウスが乗っているときのボタンの色</param>
        /// <param name="action">押したときに発火するアクション</param>
        /// <param name="label">ボタンのテキスト</param>
        /// <param name="scale">ボタンのサイズ 変更しないなら不要</param>
        private static SimpleButton CreateButton(
            string name,
            Vector3 localPosition,
            Color32 normalColor,
            Color32 hoverColor,
            Action action,
            string label,
            Vector2? scale = null,
            bool isActive = true)
        {
            var button = new SimpleButton(CredentialsPatch.TohLogo.transform, name, localPosition, normalColor, hoverColor, action, label, isActive);
            if (scale.HasValue)
            {
                button.Scale = scale.Value;
            }
            return button;
        }

        // プレイメニュー，アカウントメニュー，クレジット画面が開かれたらロゴとボタンを消す
        [HarmonyPatch(nameof(MainMenuManager.OpenGameModeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenOnlineMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenEnterCodeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.ClickBackOnline))]
        [HarmonyPatch(nameof(MainMenuManager.OpenAccountMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenCredits))]
        [HarmonyPostfix]
        public static void OpenMenuPostfix()
        {
            if (CredentialsPatch.TohLogo != null)
            {
                CredentialsPatch.TohLogo.gameObject.SetActive(false);
            }
        }
        [HarmonyPatch(nameof(MainMenuManager.ResetScreen)), HarmonyPostfix]
        public static void ResetScreenPostfix()
        {
            if (CredentialsPatch.TohLogo != null)
            {
                CredentialsPatch.TohLogo.gameObject.SetActive(true);
            }
        }
        // 元の位置(ボタンを中央に寄せた後で、戻せるように覚えておく)
        private static float createX, enterCodeX;
        private static MainMenuManager remembered;

        [HarmonyPatch(nameof(MainMenuManager.OpenOnlineMenu)), HarmonyPostfix]
        public static void FindGameButtonDisable(MainMenuManager __instance)
        {
            var parent = __instance.createGameButton.transform.parent;
            var enterCodeButton = parent.Find("Enter Code Button");
            if (remembered != __instance)
            {
                remembered = __instance;
                createX = __instance.createGameButton.transform.localPosition.x;
                if (enterCodeButton != null) enterCodeX = enterCodeButton.localPosition.x;
            }

            // [TOH-KR] MOD限定公開が ON のときは公開部屋の検索を出す(MOD の部屋だけが並ぶ)
            ModOnlyRoom.Apply();
            var search = ModOnlyRoom.Enabled;
            __instance.findGameButton.gameObject.SetActive(search);
            //中央Line
            var line = __instance.findGameButton.gameObject.transform.parent.Find("Line");
            if (line != null)
            {
                line.gameObject.SetActive(search);
            }
            //検索を出さないときは、ロビー作成、コード入力ボタンを中央に移動
            __instance.createGameButton.transform.SetLocalX(search ? createX : 0);
            if (enterCodeButton != null)
            {
                enterCodeButton.gameObject.transform.SetLocalX(search ? enterCodeX : 0);
            }
        }
    }
}
