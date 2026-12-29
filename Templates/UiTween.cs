using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TownOfHost.Templates;

/// <summary>画面の部品を、なめらかに動かすための小さな道具(イージング)</summary>
public static class UiTween
{
    private sealed class Tween
    {
        public float Elapsed;
        public float Delay;
        public float Duration;
        public Func<bool> Alive;
        public Action<float> Apply;
        public Action Done;
    }

    private sealed class HoverState
    {
        public SpriteRenderer Box;
        public Color Normal;
        public Color Over;
        public float Grow;
        public float Amount;
        public bool Hovering;
    }

    private static readonly List<Tween> tweens = new();
    private static readonly List<HoverState> hovers = new();

    public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
    public static float OutBack(float t)
    {
        const float s = 1.4f;
        var u = t - 1f;
        return 1f + (s + 1f) * u * u * u + s * u * u;
    }

    /// <summary>apply には 0 から 1 までの進み具合(イージング前)が渡される</summary>
    private static void Add(Func<bool> alive, float duration, float delay, Action<float> apply, Action done = null)
    {
        apply(0f);
        tweens.Add(new Tween { Alive = alive, Duration = duration, Delay = delay, Apply = apply, Done = done });
    }

    /// <summary>offset だけずれた所から、今の位置へ滑り込みながら表れる</summary>
    public static void SlideIn(GameObject target, Vector3 offset, float duration = 0.25f, float delay = 0f, bool fade = true)
    {
        var transform = target.transform;
        var end = transform.localPosition;
        // 中の部品が自分でフェードするときは fade を false にする(二重にかけると透明のまま残る)
        var alpha = fade ? Fader(target) : null;
        Add(() => target != null, duration, delay, t =>
        {
            transform.localPosition = end + offset * (1f - OutCubic(t));
            alpha?.Invoke(OutCubic(t));
        });
    }

    /// <summary>少し小さい状態から、はずむように元の大きさになる</summary>
    public static void PopIn(GameObject target, float from = 0.9f, float duration = 0.28f, float delay = 0f)
    {
        var transform = target.transform;
        var end = transform.localScale;
        var fade = Fader(target);
        Add(() => target != null, duration, delay, t =>
        {
            transform.localScale = end * Mathf.LerpUnclamped(from, 1f, OutBack(t));
            fade(OutCubic(Mathf.Min(1f, t * 1.6f)));
        });
    }

    /// <summary>小さくなりながら消えて、終わったら done を呼ぶ</summary>
    public static void PopOut(GameObject target, Action done, float duration = 0.16f)
    {
        var transform = target.transform;
        var start = transform.localScale;
        var fade = Fader(target);
        Add(() => target != null, duration, 0f, t =>
        {
            transform.localScale = start * Mathf.Lerp(1f, 0.93f, t * t);
            fade(1f - t);
        }, done);
    }

    /// <summary>今の高さから y まで滑らかに動かす</summary>
    public static void MoveY(Transform target, float y, float duration = 0.25f)
    {
        var start = target.localPosition;
        Add(() => target != null, duration, 0f, t =>
            target.localPosition = new Vector3(start.x, Mathf.LerpUnclamped(start.y, y, OutBack(t)), start.z));
    }

    /// <summary>マウスが乗ったら、色を変えながら少し大きくする</summary>
    public static void Hover(PassiveButton button, SpriteRenderer box, Color normal, Color over, float grow = 0.05f)
    {
        var state = new HoverState { Box = box, Normal = normal, Over = over, Grow = grow };
        hovers.Add(state);
        button.OnMouseOver.AddListener((Action)(() => state.Hovering = true));
        button.OnMouseOut.AddListener((Action)(() => state.Hovering = false));
    }

    // 子の絵と文字をまとめて、元の濃さに対する割合で透明にする
    private static Action<float> Fader(GameObject target)
    {
        var sprites = new List<(SpriteRenderer, float)>();
        foreach (var sprite in target.GetComponentsInChildren<SpriteRenderer>(true)) sprites.Add((sprite, sprite.color.a));
        var texts = new List<(TextMeshPro, float)>();
        foreach (var text in target.GetComponentsInChildren<TextMeshPro>(true)) texts.Add((text, text.alpha));

        return k =>
        {
            foreach (var (sprite, alpha) in sprites)
            {
                if (sprite == null) continue;
                var color = sprite.color;
                color.a = alpha * k;
                sprite.color = color;
            }
            foreach (var (text, alpha) in texts)
                if (text != null) text.alpha = alpha * k;
        };
    }

    public static void Update()
    {
        var delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        for (var i = hovers.Count - 1; i >= 0; i--)
        {
            var state = hovers[i];
            if (state.Box == null)
            {
                hovers.RemoveAt(i);
                continue;
            }
            var goal = state.Hovering ? 1f : 0f;
            if (state.Amount == goal) continue;
            state.Amount = Mathf.MoveTowards(state.Amount, goal, delta * 8f);
            var k = OutCubic(state.Amount);
            var color = Color.Lerp(state.Normal, state.Over, k);
            color.a *= state.Box.color.a > 0f ? 1f : 0f;
            state.Box.color = color;
            state.Box.transform.localScale = Vector3.one * (1f + state.Grow * k);
        }

        // Done の中で次の動きが足されても崩れないように、後ろから見る
        for (var i = tweens.Count - 1; i >= 0; i--)
        {
            if (i >= tweens.Count) continue;
            var tween = tweens[i];
            if (!tween.Alive())
            {
                tweens.RemoveAt(i);
                continue;
            }
            if (tween.Delay > 0f)
            {
                tween.Delay -= delta;
                continue;
            }
            tween.Elapsed += delta;
            var t = Mathf.Clamp01(tween.Elapsed / tween.Duration);
            tween.Apply(t);
            if (t < 1f) continue;
            tweens.RemoveAt(i);
            tween.Done?.Invoke();
        }
    }

    public static void Clear()
    {
        tweens.Clear();
        hovers.Clear();
    }
}
