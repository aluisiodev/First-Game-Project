using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Cores de sintaxe (JavaScript) direto nos vértices do Text: comentário, texto, palavra-chave, número e função.
    /// Não usa rich text nem uma segunda camada, então não desalinha ao rolar e "a &lt;b&gt; c" no código não vira negrito.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class RealceCodigo : BaseMeshEffect
    {
        static readonly Regex regra = new Regex(
            @"(?<c>//[^\n]*|/\*[\s\S]*?(?:\*/|$))|(?<s>`(?:[^`\\]|\\.)*`|""(?:[^""\\\n]|\\.)*""|'(?:[^'\\\n]|\\.)*')" +
            @"|\b(?<k>const|let|var|function|return|if|else|for|while|do|of|in|new|class|this|null|undefined|true|false|try|catch|finally|throw|typeof|switch|case|break|continue|default)\b" +
            @"|\b(?<n>\d+(?:\.\d+)?)\b|(?<f>\b[A-Za-z_]\w*)(?=\s*\()", RegexOptions.Compiled);

        static readonly (string grupo, Color32 cor)[] cores =
        {
            ("c", UIKit.Cor("7d8a99")), ("s", UIKit.Cor("a5d98a")), ("k", UIKit.Cor("c9a2ff")), ("n", UIKit.Cor("ffc27a")), ("f", UIKit.Cor("8fd6f2")),
        };

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            string texto = GetComponent<Text>().text;
            if (string.IsNullOrEmpty(texto)) return;

            // O gerador pode criar (ou não) letras para os espaços, conforme a versão da Unity: aceita os dois casos.
            int letras = vh.currentVertCount / 4, visiveis = 0;
            foreach (char ch in texto) if (!char.IsWhiteSpace(ch)) visiveis++;
            bool soVisiveis = letras == visiveis;
            if (!soVisiveis && letras < texto.Length) return; // não dá para saber qual letra é qual: fica sem cor

            var cor = new Color32[texto.Length];
            var pintado = new bool[texto.Length];
            foreach (Match m in regra.Matches(texto))
                foreach (var (grupo, c) in cores)
                {
                    var g = m.Groups[grupo];
                    if (!g.Success) continue;
                    for (int i = g.Index; i < g.Index + g.Length; i++) { cor[i] = c; pintado[i] = true; }
                    break;
                }

            var v = new UIVertex();
            for (int i = 0, letra = 0; i < texto.Length; i++)
            {
                if (soVisiveis && char.IsWhiteSpace(texto[i])) continue;
                if (pintado[i])
                    for (int k = 0; k < 4; k++)
                    {
                        vh.PopulateUIVertex(ref v, letra * 4 + k);
                        v.color = cor[i];
                        vh.SetUIVertex(v, letra * 4 + k);
                    }
                letra++;
            }
        }
    }
}
