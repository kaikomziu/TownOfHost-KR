using System;
using HarmonyLib;
using TMPro;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost.Modules.Ai;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class AiHudUpdatePatch
{
    public static void Postfix(HudManager __instance)
    {
        AiMcp.RunPending();
        AiUI.Update(__instance);
    }
}

/// <summary>[TOH-KR] ロビー右上の「AI」ボタンと、つなぎ方のパネル。部屋主の開始前の画面だけに出す</summary>
public static class AiUI
{
    private static GameObject button;
    private static GameObject panel;
    private static string shown;

    private static readonly Color Back = new(0.10f, 0.11f, 0.16f, 0.98f);
    private static readonly Color Item = new(0.17f, 0.18f, 0.25f, 1f);
    private static readonly Color Hover = new(0.30f, 0.32f, 0.44f, 1f);
    private static readonly Color OnColor = new(0.16f, 0.42f, 0.28f, 1f);

    public static string Command => $"claude mcp add --transport http townofhost-kr {AiMcp.Url}";

    public static void Start()
    {
        AiMcp.Start();
        if (AiMcp.Running) GUIUtility.systemCopyBuffer = AiMcp.Url;
        shown = null;
    }

    public static void Stop()
    {
        AiMcp.Stop();
        shown = null;
    }

    public static string Status()
    {
        if (!AiMcp.Running)
            return AiMcp.LastError == "" ? Translator.GetString("AiStatusOff") : AiMcp.LastError;
        var text = $"{Translator.GetString("AiStatusOn")}\n{AiMcp.Url}\n\nClaude Code:\n{Command}";
        if (AiMcp.ClientName != "") text += $"\n\n{Translator.GetString("AiConnected")}: {AiMcp.ClientName.Replace('<', '＜')}";
        if (AiTools.LastAction != "") text += $"\n{AiTools.LastAction}";
        return text;
    }

    public static void Update(HudManager hud)
    {
        var show = AiTools.Available;
        if (!show)
        {
            if (button != null && button.activeSelf) button.SetActive(false);
            ClosePanel();
            return;
        }
        if (button == null) Create(hud);
        if (!button.activeSelf) button.SetActive(true);

        if (panel == null) return;
        var state = $"{AiMcp.Running}{Status()}{AiTools.CanUndo}";
        if (state != shown) Draw(hud);
    }

    private static void Create(HudManager hud)
    {
        button = UiKit.Button(hud.transform, "TOHAiButton", Vector3.zero, new Vector2(0.62f, 0.62f), Item, Hover,
            "<b>AI</b>", 2.6f, 500, (Action)(() =>
            {
                if (panel != null) ClosePanel();
                else Draw(hud);
            })).gameObject;
        var aspect = button.AddComponent<AspectPosition>();
        aspect.Alignment = AspectPosition.EdgeAlignments.RightTop;
        aspect.DistanceFromEdge = new Vector3(3.9f, 0.5f, -25f);
        aspect.AdjustPosition();
    }

    private static void ClosePanel()
    {
        if (panel != null) UnityEngine.Object.Destroy(panel);
        panel = null;
    }

    private static void Draw(HudManager hud)
    {
        ClosePanel();
        shown = $"{AiMcp.Running}{Status()}{AiTools.CanUndo}";
        panel = UiKit.Node(hud.transform, "TOHAiPanel", new Vector3(0f, 0.2f, -60f));
        // 後ろのボタンが押されないようにする板
        UiKit.Button(panel.transform, "Back", new Vector3(0f, 0f, 0.1f), new Vector2(6.4f, 3.9f), Back, Back, null, 1f, 510, (Action)(() => { }), 0f);
        UiKit.Text(panel.transform, $"<b>{Translator.GetString("AiTitle")}</b>", new Vector3(0f, 1.65f, -0.1f), new Vector2(6f, 0.4f), 2.4f, 520);
        UiKit.Text(panel.transform, Status(), new Vector3(0f, 0.15f, -0.1f), new Vector2(5.9f, 2.4f), 1.6f, 520,
            TextAlignmentOptions.TopLeft, true);

        void Add(string key, float x, Color color, Action onClick)
            => UiKit.Button(panel.transform, key, new Vector3(x, -1.5f, -0.1f), new Vector2(1.45f, 0.46f), color, Hover,
                Translator.GetString(key), 1.6f, 515, onClick);

        Add(AiMcp.Running ? "AiTurnOff" : "AiTurnOn", -2.3f, AiMcp.Running ? Item : OnColor, () =>
        {
            if (AiMcp.Running) Stop(); else Start();
        });
        Add("AiCopy", -0.77f, Item, () => { if (AiMcp.Running) GUIUtility.systemCopyBuffer = Command; });
        Add("AiUndo", 0.77f, Item, () =>
        {
            if (AiTools.CanUndo) AiTools.Undo();
            shown = null;
        });
        Add("AiClose", 2.3f, Item, ClosePanel);
    }

    /// <summary>ボタンが押せない時のための、チャットの /ai</summary>
    public static void OnCommand(string[] args)
    {
        var sub = args.Length > 1 ? args[1] : "";
        if (!AiTools.Available) { Reply(Translator.GetString("AiLobbyOnly")); return; }
        if (sub == "on") Start();
        else if (sub == "off") Stop();
        else if (sub == "undo" && AiTools.CanUndo) AiTools.Undo();
        Reply($"{Status()}\n/ai on ・ /ai off ・ /ai undo");
    }

    private static void Reply(string text)
        => Utils.SendMessage(text, PlayerControl.LocalPlayer.PlayerId, Translator.GetString("AiTitle"));
}
