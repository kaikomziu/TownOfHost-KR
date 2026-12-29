using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost;

/// <summary>
/// タイトル画面を丸ごと作り替える。バニラの飾りと左のメニューは隠して、背景とボタンを自分で描き、
/// 押されたら元のボタンの処理を呼ぶ(EndlessHostRoles の作り方を参考。コードと画像は独自)
/// </summary>
[HarmonyPatch(typeof(MainMenuManager))]
public static class TitleScreen
{
    private static GameObject root;
    private static Transform rightPanel;
    private static Vector3 rightPanelOrigin;
    private static bool panelOpen;
    private static float panelAmount;
    private static MainMenuManager pending;

    public static Transform Root => root == null ? null : root.transform;

    private static float HalfWidth => Camera.main.orthographicSize * Camera.main.aspect;

    /// <summary>ロゴを置く場所(左のメニューを除いた、残りの中央)</summary>
    public static Vector3 LogoPosition => new((-HalfWidth + 3.6f + HalfWidth) / 2f, 0.55f, 0f);

    // ロゴ(CredentialsPatch)より先に、置き場所を作る
    [HarmonyPatch(nameof(MainMenuManager.Start)), HarmonyPrefix]
    public static void StartPrefix()
    {
        root = new GameObject("TOHKRTitle");
        panelOpen = false;
        panelAmount = 0f;
    }

    [HarmonyPatch(nameof(MainMenuManager.Start)), HarmonyPostfix, HarmonyPriority(Priority.Low)]
    public static void StartPostfix(MainMenuManager __instance)
    {
        pending = __instance;
        TryBuild();
    }

    // 起動した直後は文字のひな形がまだ無いので、用意できるまで待ってから組み立てる
    private static void TryBuild()
    {
        if (pending == null || root == null || !TMPTemplate.IsReady) return;
        var menu = pending;
        pending = null;
        try
        {
            Build(menu);
        }
        catch (Exception ex)
        {
            // 作れなかったときは、元の画面のまま使えるようにする
            Logger.Exception(ex, "TitleScreen");
        }
    }

    private static void Build(MainMenuManager menu)
    {
        var camera = Camera.main;
        var background = UiKit.Node(root.transform, "Background", new Vector3(0f, 0f, 10f)).AddComponent<SpriteRenderer>();
        background.sprite = Utils.LoadSprite("TownOfHost.Resources.TitleBackground.png", 100f);
        background.sortingOrder = -100;
        var size = background.sprite.bounds.size;
        var cover = Mathf.Max(HalfWidth * 2f / size.x, camera.orthographicSize * 2f / size.y);
        background.transform.localScale = new Vector3(cover, cover, 1f);

        var x = -HalfWidth + 1.85f;
        UiKit.Box(root.transform, "Side", new Vector3(x, -0.45f, 1f), new Vector2(3.15f, 4.6f), new Color(0.04f, 0.045f, 0.08f, 0.82f), 0);

        var order = 0;
        void Add(string key, PassiveButton source, Vector3 position, Vector2 scale, Color color, float font)
        {
            var button = UiKit.Button(root.transform, key, position, scale, color, Color.Lerp(color, Color.white, 0.28f),
                null, 1f, 0, (Action)(() =>
                {
                    // 元のボタンが押せない状態(サインイン前など)なら、何もしない
                    if (source == null || !source.enabled) return;
                    source.OnClick.Invoke();
                }));
            UiKit.Box(button.transform, "Stripe", new Vector3(-scale.x / 2f + 0.11f, 0f, -0.01f), new Vector2(0.08f, scale.y - 0.16f),
                new Color(1f, 0.6f, 0.15f, 1f), 0);
            UiKit.Text(button.transform, $"<b>{GetString(key)}</b>", new Vector3(0.08f, 0f, -0.02f), new Vector2(scale.x - 0.35f, scale.y - 0.06f), font, 0);
            // 上から順に、左から滑り込む
            UiTween.SlideIn(button.gameObject, new Vector3(-0.8f, 0f, 0f), 0.35f, order++ * 0.05f);
        }

        var main = new Color(0.86f, 0.42f, 0.08f, 1f);
        var sub = new Color(0.16f, 0.17f, 0.26f, 1f);
        var wide = new Vector2(2.75f, 0.5f);
        var half = new Vector2(1.34f, 0.44f);
        Add("Title.Play", menu.playButton, new Vector3(x, 1.4f, 0f), new Vector2(2.75f, 0.78f), main, 3.4f);
        Add("Title.Inventory", menu.inventoryButton, new Vector3(x, 0.65f, 0f), wide, sub, 2.3f);
        Add("Title.Shop", menu.shopButton, new Vector3(x, 0.08f, 0f), wide, sub, 2.3f);
        Add("Title.News", menu.newsButton, new Vector3(x, -0.49f, 0f), wide, sub, 2.3f);
        Add("Title.Account", menu.myAccountButton, new Vector3(x, -1.06f, 0f), wide, sub, 2.3f);
        Add("Title.Settings", menu.settingsButton, new Vector3(x, -1.63f, 0f), wide, sub, 2.3f);
        Add("Title.Credits", menu.creditsButton, new Vector3(x - 0.705f, -2.2f, 0f), half, sub, 1.9f);
        Add("Title.Quit", menu.quitButton, new Vector3(x + 0.705f, -2.2f, 0f), half, new Color(0.34f, 0.12f, 0.15f, 1f), 1.9f);

        // バニラの飾りと左のメニューを隠す
        Hide("BackgroundTexture");
        Hide("LOGO-AU");
        var particles = Object.FindObjectOfType<PlayerParticles>();
        if (particles != null) particles.gameObject.SetActive(false);
        var leftPanel = GameObject.Find("LeftPanel") ?? menu.playButton.transform.parent.gameObject;
        leftPanel.SetActive(false);

        // 右の画面(プレイやアカウント)は、開くときだけ横から滑り込ませる
        var panel = GameObject.Find("RightPanel");
        if (panel == null) return;
        var aspect = panel.GetComponent<AspectPosition>();
        if (aspect != null) Object.Destroy(aspect);
        rightPanel = panel.transform;
        rightPanelOrigin = rightPanel.localPosition;
        rightPanel.localPosition = rightPanelOrigin + new Vector3(20f, 0f, 0f);
        var frame = panel.GetComponent<SpriteRenderer>();
        if (frame != null) frame.color = new Color(0.36f, 0.38f, 0.55f, 1f);
    }

    private static void Hide(string name)
    {
        var target = GameObject.Find(name);
        if (target != null) target.SetActive(false);
    }

    [HarmonyPatch(nameof(MainMenuManager.OpenGameModeMenu))]
    [HarmonyPatch(nameof(MainMenuManager.OpenOnlineMenu))]
    [HarmonyPatch(nameof(MainMenuManager.OpenEnterCodeMenu))]
    [HarmonyPatch(nameof(MainMenuManager.ClickBackOnline))]
    [HarmonyPatch(nameof(MainMenuManager.OpenAccountMenu))]
    [HarmonyPatch(nameof(MainMenuManager.OpenCredits))]
    [HarmonyPostfix]
    public static void OpenPanel() => panelOpen = true;

    [HarmonyPatch(nameof(MainMenuManager.ResetScreen)), HarmonyPostfix]
    public static void ClosePanel() => panelOpen = false;

    [HarmonyPatch(nameof(MainMenuManager.LateUpdate)), HarmonyPostfix]
    public static void LateUpdatePostfix()
    {
        TryBuild();
        if (root == null || rightPanel == null) return;
        panelAmount = Mathf.MoveTowards(panelAmount, panelOpen ? 1f : 0f, Time.unscaledDeltaTime * 3.5f);
        var away = panelAmount <= 0f ? 20f : 7f * (1f - UiTween.OutCubic(panelAmount));
        rightPanel.localPosition = rightPanelOrigin + new Vector3(away, 0f, 0f);
    }
}
