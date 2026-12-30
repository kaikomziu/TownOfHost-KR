using System;
using System.Collections.Generic;
using System.Linq;
using TownOfHost.Modules;
using TownOfHost.Modules.OptionItems.Interfaces;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

/// <summary>役職を選びやすくする操作(右クリックで追加・有効だけ表示・まとめてオンオフ)</summary>
public static partial class OptionsUi
{
    private static bool onlyEnabled;
    /// <summary>「全部OFF」を 1 回押した時刻。続けてもう 1 回押すと実行する</summary>
    private static float offArmedAt = -10f;
    private const float ArmSeconds = 3f;
    /// <summary>今表示しているカードの位置(右クリックの判定に使う)</summary>
    private static readonly List<(Vector2 Center, OptionItem Option)> cardAreas = new();

    private static bool OffArmed => Time.unscaledTime - offArmedAt < ArmSeconds;

    /// <summary>右クリック: 追加・外す。Shift + 右クリック: 人数を増やす</summary>
    private static void ReadRightClick()
    {
        if (!Input.GetMouseButtonDown(1)) return;
        var mouse = root.transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        foreach (var (center, option) in cardAreas)
        {
            if (Mathf.Abs(mouse.x - center.x) > 0.64f || Mathf.Abs(mouse.y - center.y) > 0.255f) continue;

            var shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            var count = option.Children.FirstOrDefault(c => c.Name == "Maximum");
            if (!shift) option.SetValue(option.GetBool() ? 0 : 10); // 10 は 100%
            else if (!option.GetBool()) option.SetValue(10);
            else count?.SetValue(count.CurrentValue + 1);

            selected = option;
            detailScroll = 0;
            animateDetail = true;
            changed = option;
            dirty = true;
            return;
        }
    }

    /// <summary>まとめて切り替える。保存と送信は最後に 1 回だけにする</summary>
    private static void SetAllRoles(bool enable)
    {
        foreach (var option in OptionsOf(tab).Where(o => o is IRoleOptionItem && IsShown(o)).ToList())
        {
            // すでに入れてある役職の出現率は変えない
            if (enable && option.GetBool()) continue;
            option.SetValue(enable ? 10 : 0, false, false);
        }
        OptionSaver.Save();
        OptionItem.SyncAllOptions();
        animateList = true;
        dirty = true;
    }

    /// <summary>役職一覧の下のボタン</summary>
    private static void DrawRoleButtons(Transform parent)
    {
        const float y = -2.56f;
        var size = new Vector2(1.28f, 0.36f);
        var filterColor = onlyEnabled ? Color.Lerp(Item, Accent, 0.55f) : Item;
        UiKit.Button(parent, "OnlyEnabled", new Vector3(-2.3f, y, -0.1f), size, filterColor, Hover,
            GetString(onlyEnabled ? "OptionsUi.ShowAll" : "OptionsUi.OnlyEnabled"), 1.5f, OrderItem, (Action)(() =>
            {
                if (closing) return;
                onlyEnabled = !onlyEnabled;
                listScroll = 0;
                animateList = true;
                dirty = true;
            }));
        UiKit.Button(parent, "AllOn", new Vector3(-0.95f, y, -0.1f), size, Item, Hover,
            GetString("OptionsUi.AllOn"), 1.5f, OrderItem, (Action)(() =>
            {
                if (!closing) SetAllRoles(true);
            }));
        var armed = OffArmed;
        UiKit.Button(parent, "AllOff", new Vector3(0.4f, y, -0.1f), size, armed ? new Color(0.62f, 0.2f, 0.24f, 1f) : Item, Hover,
            GetString(armed ? "OptionsUi.AllOffConfirm" : "OptionsUi.AllOff"), 1.5f, OrderItem, (Action)(() =>
            {
                if (closing) return;
                if (OffArmed)
                {
                    offArmedAt = -10f;
                    SetAllRoles(false);
                    return;
                }
                offArmedAt = Time.unscaledTime;
                dirty = true;
            }));
    }
}
