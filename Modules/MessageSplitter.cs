using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TownOfHost;

/// <summary>
/// [TOH-KR] 長いチャットを、何回かに分けて送れる長さに切る。
/// 改行、句点、空白の順に切れ目を探し、タグの途中では切らない。
/// 大きさや色のタグは、切れ目でいったん閉じて、次のメッセージの頭で開き直す。
/// </summary>
public static class MessageSplitter
{
    public const int MaxBytes = 900; // 1 回に送る長さ(UTF-8 のバイト数)
    public const int MaxLines = 20;  // 1 回に送る行数

    private static readonly string[] PairTags = { "size", "color", "b", "i", "u", "s", "line-height", "align", "font", "voffset", "mark", "material" };

    public static List<string> Split(string text, int maxBytes = MaxBytes, int maxLines = MaxLines)
    {
        var tokens = Tokenize(text);
        var result = new List<string>();
        var open = new List<(string name, string tag)>(); // 開いたままのタグ
        var start = 0;
        while (start < tokens.Count)
        {
            var state = new List<(string name, string tag)>(open);
            var bytes = state.Sum(t => Bytes(t.tag));
            var lines = 1;
            var end = start;
            int newline = -1, period = -1, space = -1; // 切れ目の候補(この位置の手前で切る)
            while (end < tokens.Count)
            {
                var token = tokens[end];
                var isBreak = token is "\n" or "<br>";
                Apply(state, token);
                var size = Bytes(token);
                if (end > start && (bytes + size + state.Sum(t => t.name.Length + 3) > maxBytes || (isBreak && lines >= maxLines))) break;
                bytes += size;
                end++;
                if (isBreak) { lines++; newline = end; }
                else if (token is "。" or "、") period = end;
                else if (token is " " or "　") space = end;
            }
            if (end < tokens.Count)
            {
                // 短くなりすぎない位置にある切れ目を選ぶ
                var half = start + (end - start) / 2;
                if (newline > half) end = newline;
                else if (period > half) end = period;
                else if (space > half) end = space;
            }

            var part = new StringBuilder();
            foreach (var (_, tag) in open) part.Append(tag);
            var visible = false;
            for (var i = start; i < end; i++)
            {
                var token = tokens[i];
                part.Append(token);
                Apply(open, token);
                if (!IsTag(token) && !string.IsNullOrWhiteSpace(token)) visible = true;
            }
            for (var i = open.Count - 1; i >= 0; i--) part.Append($"</{open[i].name}>");
            if (visible) result.Add(part.ToString().TrimEnd('\n'));
            start = end;
        }
        return result;
    }

    private static int Bytes(string s) => Encoding.UTF8.GetByteCount(s);
    private static bool IsTag(string token) => token.Length > 2 && token[0] == '<' && token[^1] == '>';

    // 1 文字ずつ(絵文字などの 2 つ組はまとめて)とタグに分ける
    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        for (var i = 0; i < text.Length;)
        {
            var length = 1;
            if (text[i] == '<')
            {
                var close = text.IndexOf('>', i + 1);
                var next = text.IndexOf('<', i + 1);
                if (close > i + 1 && (next < 0 || close < next) && close - i < 100) length = close - i + 1;
            }
            else if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length) length = 2;
            tokens.Add(text.Substring(i, length));
            i += length;
        }
        return tokens;
    }

    private static void Apply(List<(string name, string tag)> open, string token)
    {
        if (!IsTag(token)) return;
        var body = token[1..^1];
        if (body.StartsWith('/'))
        {
            var name = body[1..].Trim().ToLowerInvariant();
            var index = open.FindLastIndex(t => t.name == name);
            if (index >= 0) open.RemoveAt(index);
            return;
        }
        var tagName = body.StartsWith('#') ? "color" : body.Split('=', ' ')[0].ToLowerInvariant();
        if (PairTags.Contains(tagName)) open.Add((tagName, token));
    }
}
