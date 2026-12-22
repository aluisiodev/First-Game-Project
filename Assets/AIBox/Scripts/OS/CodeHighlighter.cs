using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Syntax colors (JavaScript) straight on the Text vertices: comment, string, keyword, number and function.
    /// Uses neither rich text nor a second layer, so it does not misalign when scrolling and "a &lt;b&gt; c" in the code does not turn bold.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class CodeHighlighter : BaseMeshEffect
    {
        static readonly Regex rule = new Regex(
            @"(?<c>//[^\n]*|/\*[\s\S]*?(?:\*/|$))|(?<s>`(?:[^`\\]|\\.)*`|""(?:[^""\\\n]|\\.)*""|'(?:[^'\\\n]|\\.)*')" +
            @"|\b(?<k>const|let|var|function|return|if|else|for|while|do|of|in|new|class|this|null|undefined|true|false|try|catch|finally|throw|typeof|switch|case|break|continue|default)\b" +
            @"|\b(?<n>\d+(?:\.\d+)?)\b|(?<f>\b[A-Za-z_]\w*)(?=\s*\()", RegexOptions.Compiled);

        static readonly (string group, Color32 color)[] colors =
        {
            ("c", UIKit.Hex("7d8a99")), ("s", UIKit.Hex("a5d98a")), ("k", UIKit.Hex("c9a2ff")), ("n", UIKit.Hex("ffc27a")), ("f", UIKit.Hex("8fd6f2")),
        };

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            string text = GetComponent<Text>().text;
            if (string.IsNullOrEmpty(text)) return;

            // The generator may (or may not) create letters for spaces, depending on the Unity version: accepts both cases.
            int letters = vh.currentVertCount / 4, visibleCount = 0;
            foreach (char ch in text) if (!char.IsWhiteSpace(ch)) visibleCount++;
            bool visibleOnly = letters == visibleCount;
            if (!visibleOnly && letters < text.Length) return; // no way to know which letter is which: stays without color

            var color = new Color32[text.Length];
            var painted = new bool[text.Length];
            foreach (Match m in rule.Matches(text))
                foreach (var (group, c) in colors)
                {
                    var g = m.Groups[group];
                    if (!g.Success) continue;
                    for (int i = g.Index; i < g.Index + g.Length; i++) { color[i] = c; painted[i] = true; }
                    break;
                }

            var v = new UIVertex();
            for (int i = 0, letter = 0; i < text.Length; i++)
            {
                if (visibleOnly && char.IsWhiteSpace(text[i])) continue;
                if (painted[i])
                    for (int k = 0; k < 4; k++)
                    {
                        vh.PopulateUIVertex(ref v, letter * 4 + k);
                        v.color = color[i];
                        vh.SetUIVertex(v, letter * 4 + k);
                    }
                letter++;
            }
        }
    }
}
