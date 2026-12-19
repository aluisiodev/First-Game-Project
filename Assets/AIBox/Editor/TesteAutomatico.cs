using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Menu "AI-Box > Teste automático": entra no Play, joga sozinho um cenário (AutoTeste) e sai.
    /// Os prints e o log ficam em &lt;projeto&gt;/Capturas/teste/. "Todos" roda os 5 cenários em sequência.
    /// </summary>
    [InitializeOnLoad]
    public static class TesteAutomatico
    {
        const string ChaveAtual = "AIBox.Teste.Atual";
        const string ChaveFila = "AIBox.Teste.Fila";
        const string ChaveMaximizou = "AIBox.Teste.Maximizou";
        const string ChaveFundo = "AIBox.Teste.RodavaEmFundo";
        const string Cena = "Assets/Scenes/Quarto_Prototipo.unity";

        static TesteAutomatico()
        {
            EditorApplication.playModeStateChanged += MudouModo;
            EditorApplication.update += LerComando;
        }

        // Comando por arquivo (para rodar sem clicar nos menus): grave uma linha em <projeto>/Temp/aibox_comando.txt.
        //   parar            -> sai do Play e esvazia a fila de testes
        //   gerar            -> AI-Box > Gerar quarto protótipo
        //   teste A,B,C,D,E  -> roda esses cenários em sequência
        const string ArquivoComando = "Temp/aibox_comando.txt";
        static double proximaLeitura;

        static void LerComando()
        {
            if (EditorApplication.timeSinceStartup < proximaLeitura) return;
            proximaLeitura = EditorApplication.timeSinceStartup + 1.0;
            if (!System.IO.File.Exists(ArquivoComando)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string cmd = System.IO.File.ReadAllText(ArquivoComando).Trim();
            System.IO.File.Delete(ArquivoComando);
            Debug.Log("[AI-Box] comando: " + cmd);
            if (cmd == "parar")
            {
                SessionState.SetString(ChaveFila, "");
                if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
            else if (cmd == "gerar")
            {
                if (!EditorApplication.isPlaying) AIBox.Ferramentas.QuartoPrototipoBuilder.Gerar();
            }
            else if (cmd.StartsWith("teste "))
            {
                Rodar(cmd.Substring(6).Trim());
            }
        }

        [MenuItem("AI-Box/Teste automático/A · modo normal, caixa fechada")] static void A() => Rodar("A");
        [MenuItem("AI-Box/Teste automático/B · DEV mode, sinal aberto")] static void B() => Rodar("B");
        [MenuItem("AI-Box/Teste automático/C · pro player")] static void C() => Rodar("C");
        [MenuItem("AI-Box/Teste automático/D · denúncia")] static void D() => Rodar("D");
        [MenuItem("AI-Box/Teste automático/E · surto")] static void E() => Rodar("E");
        [MenuItem("AI-Box/Teste automático/Todos (A a E)")] static void Todos() => Rodar("A,B,C,D,E");
        [MenuItem("AI-Box/Teste automático/Finais (B a E)")] static void Finais() => Rodar("B,C,D,E");

        static void Rodar(string fila)
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Cena);
            SessionState.SetString(ChaveFila, fila);
            // Sem isto o Play congela quando o Unity perde o foco (o teste roda com a janela em segundo plano).
            if (!SessionState.GetBool(ChaveFundo + ".salvo", false))
            {
                SessionState.SetBool(ChaveFundo, PlayerSettings.runInBackground);
                SessionState.SetBool(ChaveFundo + ".salvo", true);
            }
            PlayerSettings.runInBackground = true;
            Proximo();
        }

        static void Proximo()
        {
            string fila = SessionState.GetString(ChaveFila, "");
            if (string.IsNullOrEmpty(fila))
            {
                SessionState.EraseString(ChaveAtual);
                Debug.Log("[AI-Box] Teste automático terminou. Veja Capturas/teste/.");
                return;
            }
            var partes = fila.Split(',');
            SessionState.SetString(ChaveAtual, partes[0].Trim());
            SessionState.SetString(ChaveFila, string.Join(",", partes, 1, partes.Length - 1));
            MaximizarGameView(true);
            EditorApplication.isPlaying = true;
        }

        static void MudouModo(PlayModeStateChange m)
        {
            if (m == PlayModeStateChange.EnteredPlayMode)
            {
                string atual = SessionState.GetString(ChaveAtual, "");
                if (string.IsNullOrEmpty(atual)) return;
                var go = new GameObject("AutoTeste");
                go.AddComponent<AutoTeste>().cenario = atual;
            }
            else if (m == PlayModeStateChange.EnteredEditMode)
            {
                if (string.IsNullOrEmpty(SessionState.GetString(ChaveAtual, ""))) return;
                SessionState.EraseString(ChaveAtual);
                if (string.IsNullOrEmpty(SessionState.GetString(ChaveFila, "")))
                {
                    MaximizarGameView(false);
                    if (SessionState.GetBool(ChaveFundo + ".salvo", false))
                    {
                        PlayerSettings.runInBackground = SessionState.GetBool(ChaveFundo, false);
                        SessionState.EraseBool(ChaveFundo);
                        SessionState.EraseBool(ChaveFundo + ".salvo");
                    }
                    Debug.Log("[AI-Box] Teste automático terminou. Veja Capturas/teste/.");
                    return;
                }
                EditorApplication.delayCall += Proximo;
            }
        }

        static void MaximizarGameView(bool maximizar)
        {
            try
            {
                var tipo = Type.GetType("UnityEditor.GameView,UnityEditor");
                if (tipo == null) return;
                var janela = EditorWindow.GetWindow(tipo, false, null, false);
                if (janela == null) return;
                if (maximizar && !janela.maximized) { janela.maximized = true; SessionState.SetBool(ChaveMaximizou, true); }
                else if (!maximizar && SessionState.GetBool(ChaveMaximizou, false)) { janela.maximized = false; SessionState.EraseBool(ChaveMaximizou); }
            }
            catch (Exception) { }
        }
    }
}
