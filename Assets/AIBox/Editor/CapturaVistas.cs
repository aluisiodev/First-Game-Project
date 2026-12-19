using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIBox.Ferramentas
{
    /// <summary>
    /// Tira prints da cena aberta a partir de pontos fixos do quarto, de dia e de noite,
    /// sem precisar entrar no Play. Salva em "Capturas/" na raiz do projeto (fora de Assets).
    /// Menu: AI-Box > Capturar vistas (dia e noite).
    /// </summary>
    public static class CapturaVistas
    {
        const int Largura = 1280;
        const int Altura = 720;
        const string Pasta = "Capturas";

        struct Vista
        {
            public string nome;
            public Vector3 posicao;
            public Vector3 alvo;
            public float fov;

            public Vista(string nome, Vector3 posicao, Vector3 alvo, float fov)
            {
                this.nome = nome;
                this.posicao = posicao;
                this.alvo = alvo;
                this.fov = fov;
            }
        }

        // Quarto: x de -2,5 a 2,5 (leste = janela), z de -2 a 2 (norte = mesa), altura 2,6.
        static Vista[] Vistas() => new[]
        {
            new Vista("1_entrada_olhando_mesa", new Vector3(-0.4f, 1.6f, -1.7f), new Vector3(0.3f, 0.9f, 1.6f), 70f),
            new Vista("2_sentado_na_mesa", new Vector3(0.55f, 1.2f, 0.85f), new Vector3(0.55f, 0.95f, 1.9f), 70f),
            new Vista("3_janela", new Vector3(-0.2f, 1.6f, 0.4f), new Vector3(2.5f, 1.45f, 0.8f), 70f),
            new Vista("4_tv_e_impressora", new Vector3(0.6f, 1.6f, 1.3f), new Vector3(-0.2f, 0.8f, -1.9f), 75f),
            new Vista("5_cama", new Vector3(1.4f, 1.6f, -0.6f), new Vector3(-2.2f, 0.6f, 1.0f), 70f),
            new Vista("6_visao_geral", new Vector3(2.3f, 2.45f, -1.85f), new Vector3(-1.2f, 0.4f, 1.0f), 95f),
            new Vista("7_vendo_tv", new Vector3(1.25f, 0.98f, -0.72f), new Vector3(1.25f, 0.71f, -1.55f), 65f),
            new Vista("8_corredor_cozinha", new Vector3(-0.4f, 1.45f, -2.5f), new Vector3(0.4f, 1.0f, -6.0f), 80f),
            new Vista("9_banheiro", new Vector3(-0.6f, 1.45f, -2.9f), new Vector3(-2.2f, 1.0f, -4.0f), 80f),
            new Vista("10_cozinha_geladeira", new Vector3(1.8f, 1.45f, -3.2f), new Vector3(-1.6f, 0.9f, -5.6f), 80f),
        };

        [MenuItem("AI-Box/Capturar vistas (dia e noite)")]
        public static void Capturar()
        {
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoite>();
            Camera referencia = ciclo != null && ciclo.cameraJogador != null ? ciclo.cameraJogador : Camera.main;
            if (referencia == null)
            {
                EditorUtility.DisplayDialog("AI-Box", "Abra a cena Quarto_Prototipo antes (não achei a câmera do jogador).", "Ok");
                return;
            }

            string pasta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Pasta);
            Directory.CreateDirectory(pasta);

            bool noiteOriginal = ciclo != null && ciclo.noite;
            var go = new GameObject("Camera_Captura_Temporaria") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(Largura, Altura, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var tex = new Texture2D(Largura, Altura, TextureFormat.RGB24, false);
            var efeito = referencia.GetComponent<EfeitoPixel>();
            bool pixelar = efeito != null && efeito.enabled && efeito.modo != EfeitoPixel.Modo.Desligado;
            int alturaBaixa = pixelar ? efeito.alturaPixels : Altura;
            int larguraBaixa = Mathf.RoundToInt(alturaBaixa * (float)Largura / Altura);
            var rtBaixa = new RenderTexture(larguraBaixa, alturaBaixa, 24, RenderTextureFormat.ARGB32)
                { filterMode = FilterMode.Point, antiAliasing = 1 };
            int total = 0;

            try
            {
                var cam = go.AddComponent<Camera>();
                cam.CopyFrom(referencia);
                cam.targetTexture = pixelar ? rtBaixa : rt;
                cam.enabled = false;

                var modos = ciclo != null ? new[] { false, true } : new[] { false };
                foreach (bool noite in modos)
                {
                    if (ciclo != null)
                    {
                        ciclo.noite = noite;
                        ciclo.Aplicar();
                        cam.backgroundColor = ciclo.cameraJogador != null ? ciclo.cameraJogador.backgroundColor : cam.backgroundColor;
                    }

                    foreach (var v in Vistas())
                    {
                        cam.transform.SetPositionAndRotation(v.posicao, Quaternion.LookRotation(v.alvo - v.posicao, Vector3.up));
                        cam.fieldOfView = v.fov;
                        if (pixelar) Renderizar(cam, rtBaixa);
                        else Renderizar(cam, rt);

                        // Com pixel ligado, salva três versões: paleta suave (padrão), paleta dura e só pixel.
                        var variantes = pixelar
                            ? new[] { EfeitoPixel.Modo.PaletaSuave, EfeitoPixel.Modo.PixelComPaleta, EfeitoPixel.Modo.SoPixel }
                            : new[] { EfeitoPixel.Modo.Desligado };
                        foreach (var variante in variantes)
                        {
                            if (pixelar)
                            {
                                var mat = efeito.CriarMaterial(noite ? EfeitoPixel.Paleta.Noite : EfeitoPixel.Paleta.Dia);
                                mat.SetVector("_Resolucao", new Vector4(larguraBaixa, alturaBaixa, 0f, 0f));
                                mat.SetFloat("_UsarPaleta", EfeitoPixel.ValorPaleta(variante));
                                Graphics.Blit(rtBaixa, rt, mat);
                                Object.DestroyImmediate(mat);
                            }

                            var anterior = RenderTexture.active;
                            RenderTexture.active = rt;
                            tex.ReadPixels(new Rect(0, 0, Largura, Altura), 0, 0);
                            tex.Apply();
                            RenderTexture.active = anterior;

                            // Sem sufixo = visual padrão do jogo (paleta suave); os outros ficam para comparar.
                            string sufixo = variante == EfeitoPixel.Modo.PixelComPaleta ? "_paleta_dura"
                                : variante == EfeitoPixel.Modo.SoPixel ? "_sem_paleta" : "";
                            string arquivo = Path.Combine(pasta, $"{v.nome}_{(noite ? "noite" : "dia")}{sufixo}.png");
                            File.WriteAllBytes(arquivo, tex.EncodeToPNG());
                            total++;
                        }
                    }
                }
            }
            finally
            {
                if (ciclo != null)
                {
                    ciclo.noite = noiteOriginal;
                    ciclo.Aplicar();
                }
                RenderTexture.active = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(tex);
                rt.Release();
                Object.DestroyImmediate(rt);
                rtBaixa.Release();
                Object.DestroyImmediate(rtBaixa);
            }

            Debug.Log($"[AI-Box] {total} capturas salvas em {pasta}");
        }

        static void Renderizar(Camera cam, RenderTexture rt)
        {
            var pedido = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, pedido))
                RenderPipeline.SubmitRenderRequest(cam, pedido);
            else
                cam.Render();
        }
    }
}
