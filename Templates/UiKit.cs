using System;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Templates;

/// <summary>画像ファイルを使わず、コードだけで画面の部品を作る道具</summary>
public static class UiKit
{
    private const int UiLayer = 5;
    private static Sprite rounded;

    /// <summary>角の丸い白い四角(色と大きさは SpriteRenderer 側で変える)</summary>
    private static Sprite Rounded
    {
        get
        {
            if (rounded != null) return rounded;
            const int size = 32;
            const float radius = 10f;
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
            for (var x = 0; x < size; x++)
                for (var y = 0; y < size; y++)
                {
                    var dx = Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius), 0f);
                    var dy = Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius), 0f);
                    var alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            texture.hideFlags |= HideFlags.HideAndDontSave;
            rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            rounded.hideFlags |= HideFlags.HideAndDontSave;
            return rounded;
        }
    }

    public static GameObject Node(Transform parent, string name, Vector3 position)
    {
        var node = new GameObject(name) { layer = UiLayer };
        node.transform.SetParent(parent, false);
        node.transform.localPosition = position;
        return node;
    }

    public static SpriteRenderer Box(Transform parent, string name, Vector3 position, Vector2 size, Color color, int order)
    {
        var renderer = Node(parent, name, position).AddComponent<SpriteRenderer>();
        renderer.sprite = Rounded;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    /// <summary>position は枠の中心</summary>
    public static TextMeshPro Text(Transform parent, string text, Vector3 position, Vector2 size, float fontSize, int order,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool wrap = false)
    {
        var tmp = TMPTemplate.Create("UiText", text, Color.white, fontSize, alignment, true, parent);
        tmp.gameObject.layer = UiLayer;
        tmp.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        tmp.rectTransform.sizeDelta = size;
        tmp.transform.localPosition = position;
        tmp.transform.localScale = Vector3.one;
        tmp.enableWordWrapping = wrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMax = fontSize;
        tmp.fontSizeMin = fontSize * 0.55f;
        tmp.sortingOrder = order;
        return tmp;
    }

    public static PassiveButton Button(Transform parent, string name, Vector3 position, Vector2 size, Color color, Color hover,
        string label, float fontSize, int order, Action onClick)
    {
        var box = Box(parent, name, position, size, color, order);
        var collider = box.gameObject.AddComponent<BoxCollider2D>();
        collider.size = size;
        var button = box.gameObject.AddComponent<PassiveButton>();
        button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.OnMouseOver = new UnityEngine.Events.UnityEvent();
        button.OnMouseOut = new UnityEngine.Events.UnityEvent();
        button.Colliders = new Collider2D[] { collider };
        button.OnClick.AddListener(onClick);
        button.OnMouseOver.AddListener((Action)(() => box.color = hover));
        button.OnMouseOut.AddListener((Action)(() => box.color = color));
        if (!string.IsNullOrEmpty(label))
            Text(box.transform, label, new Vector3(0f, 0f, -0.01f), size - new Vector2(0.08f, 0.02f), fontSize, order + 1);
        return button;
    }

    public static void Clear(Transform parent)
    {
        for (var i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Object.Destroy(child);
        }
    }
}
