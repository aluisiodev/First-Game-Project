using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// NEON DUELO: duelo de arena 1x1 no videogame ligado na TV (jogo inventado para o protótipo).
    /// WASD move, o mouse mira, clique ou Espaço atira. Quem fizer 3 pontos vence.
    /// Cada partida custa 20 minutos do dia. Vitórias sobem o ranking; no topo, a equipe Vórtice chama (final de e-sports).
    /// Desenhado pixel a pixel numa textura 320x180, que aparece na tela e na TV do quarto.
    /// </summary>
    public class Videogame : Interagivel
    {
        public EstadoJogo estado;
        public TelevisaoInterativa tv;
        public Transform pontoVista;
        public int pontosParaVencer = 3;
        public float minutosPorPartida = 20f;
        [Tooltip("Se preenchido, este objeto (ex.: o controle largado no tapete) só abre o videogame principal.")]
        public Videogame redirecionarPara;

        const int L = 320, A = 180;
        const float Meio = 3f; // metade do tamanho dos bonecos (6x6)

        enum Fase { Titulo, Jogando, Ponto, Fim }

        struct Tiro
        {
            public Vector2 p, v;
            public bool doJogador;
        }

        Texture2D tela;
        Color32[] px;
        ControlePrimeiraPessoa jogador;
        float abrirEm = -1f;
        GameObject raizUI;
        RawImage imagem;
        Text placar, rodape, centro;

        Fase fase = Fase.Titulo;
        Vector2 posJ, posB, alvoBot, ultimaPosJ, velJ;
        int pontosJ, pontosB;
        float recargaJ, recargaB, faseAte, trocarAlvoEm, desviarAte;
        Vector2 desvio;
        bool venceu;
        readonly List<Tiro> tiros = new List<Tiro>();
        readonly Rect[] paredes =
        {
            new Rect(150, 28, 20, 44), new Rect(150, 108, 20, 44),
            new Rect(64, 83, 44, 14), new Rect(212, 83, 44, 14),
            new Rect(96, 30, 14, 14), new Rect(210, 136, 14, 14),
        };

        // cores (neon sobre azul-noite)
        readonly Color32 corFundo = new Color32(10, 12, 26, 255);
        readonly Color32 corGrade = new Color32(18, 22, 44, 255);
        readonly Color32 corParede = new Color32(58, 66, 112, 255);
        readonly Color32 corBorda = new Color32(90, 100, 170, 255);
        readonly Color32 corJogador = new Color32(80, 232, 228, 255);
        readonly Color32 corBot = new Color32(240, 80, 200, 255);
        readonly Color32 corTiroJ = new Color32(255, 244, 150, 255);
        readonly Color32 corTiroB = new Color32(255, 120, 120, 255);

        public bool Jogando => raizUI != null && raizUI.activeSelf;
        public override string NomeExibido => "Videogame  ·  NEON DUELO";
        public override string Acao => "Jogar NEON DUELO";
        public override string DicaFoco => "";
        public override bool UsaTeclado => true;

        public static string Ranking(int vitorias) =>
            vitorias >= EstadoJogo.VitoriasParaPro ? "MESTRE · top 100"
            : vitorias >= 5 ? "DIAMANTE" : vitorias >= 3 ? "OURO" : vitorias >= 1 ? "PRATA" : "BRONZE";

        float Nivel => estado != null ? Mathf.Clamp01(estado.vitoriasVideogame / (float)EstadoJogo.VitoriasParaPro) : 0f;

        void Start()
        {
            if (redirecionarPara != null) return;
            tela = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "NeonDuelo" };
            px = new Color32[L * A];
            Desenhar();
        }

        void OnDestroy()
        {
            if (tela != null) Destroy(tela);
            if (raizUI != null) Destroy(raizUI);
        }

        public void NovoDia(int d)
        {
            if (Jogando && jogador != null) jogador.SairDoFoco();
        }

        // =====================================================================
        public override void Interagir(ControlePrimeiraPessoa quem)
        {
            if (redirecionarPara != null) { redirecionarPara.Interagir(quem); return; }
            jogador = quem;
            Transform ponto = pontoVista != null ? pontoVista : (tv != null && tv.pontoVista != null ? tv.pontoVista : transform);
            quem.Focar(this, ponto, true);
            abrirEm = Time.time + 0.35f;
        }

        public override void AoSairDoFoco()
        {
            abrirEm = -1f;
            if (fase == Fase.Jogando || fase == Fase.Ponto)
            {
                // Largou no meio: a partida não conta, mas o tempo foi.
                if (estado != null) estado.AvancarTempo(minutosPorPartida * 0.5f, true);
                if (estado != null) estado.Pensar("Larguei a partida no meio. O time adversário deve estar rindo.", 3f);
            }
            fase = Fase.Titulo;
            tiros.Clear();
            if (raizUI != null) raizUI.SetActive(false);
            if (tv != null) tv.PararExterno();
        }

        void Abrir()
        {
            if (raizUI == null) Construir();
            raizUI.SetActive(true);
            fase = Fase.Titulo;
            if (tv != null) tv.MostrarExterno(tela);
            AtualizarTextos();
        }

        // =====================================================================
        void Update()
        {
            if (redirecionarPara != null) return;
            if (abrirEm > 0f && Time.time >= abrirEm)
            {
                abrirEm = -1f;
                Abrir();
            }
            if (!Jogando) return;

            var mouse = Mouse.current;
            var teclado = Keyboard.current;
            bool atirar = (mouse != null && mouse.leftButton.isPressed) || (teclado != null && teclado.spaceKey.isPressed);
            bool comecar = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.spaceKey.wasPressedThisFrame));
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            switch (fase)
            {
                case Fase.Titulo:
                    if (comecar && Time.time > faseAte) ComecarPartida();
                    break;
                case Fase.Jogando:
                    Passo(dt, teclado, mouse, atirar);
                    break;
                case Fase.Ponto:
                    if (Time.time >= faseAte) { Reposicionar(); fase = Fase.Jogando; }
                    break;
                case Fase.Fim:
                    if (Time.time >= faseAte) { fase = Fase.Titulo; faseAte = Time.time + 0.3f; }
                    break;
            }
            Desenhar();
            AtualizarTextos();
        }

        /// <summary>Para o teste automático: joga uma partida inteira de uma vez (sem precisar de mão humana).</summary>
        public void SimularPartida(bool vencer)
        {
            pontosJ = vencer ? pontosParaVencer : 1;
            pontosB = vencer ? 1 : pontosParaVencer;
            TerminarPartida(vencer);
        }

        void ComecarPartida()
        {
            pontosJ = pontosB = 0;
            Reposicionar();
            fase = Fase.Jogando;
        }

        void Reposicionar()
        {
            posJ = new Vector2(28f, 90f);
            posB = new Vector2(292f, 90f);
            ultimaPosJ = posJ;
            alvoBot = posB;
            tiros.Clear();
            recargaJ = 0.2f;
            recargaB = 0.9f;
            trocarAlvoEm = 0f;
        }

        void Passo(float dt, Keyboard teclado, Mouse mouse, bool atirar)
        {
            // ---- jogador
            Vector2 dir = Vector2.zero;
            if (teclado != null)
            {
                if (teclado.wKey.isPressed) dir.y += 1f;
                if (teclado.sKey.isPressed) dir.y -= 1f;
                if (teclado.aKey.isPressed) dir.x -= 1f;
                if (teclado.dKey.isPressed) dir.x += 1f;
            }
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            posJ = Mover(posJ, dir * 82f * dt);
            velJ = (posJ - ultimaPosJ) / Mathf.Max(dt, 0.001f);
            ultimaPosJ = posJ;

            recargaJ -= dt;
            if (atirar && recargaJ <= 0f && mouse != null)
            {
                Vector2 mira = MouseNaTela(mouse);
                Vector2 d = mira - posJ;
                if (d.sqrMagnitude > 1f)
                {
                    tiros.Add(new Tiro { p = posJ, v = d.normalized * 200f, doJogador = true });
                    recargaJ = 0.3f;
                }
            }

            // ---- bot (fica melhor conforme o ranking sobe)
            float nivel = Nivel;
            recargaB -= dt;
            trocarAlvoEm -= dt;
            if (trocarAlvoEm <= 0f)
            {
                trocarAlvoEm = Random.Range(0.6f, 1.3f);
                for (int t = 0; t < 12; t++)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    var p = posJ + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(70f, 120f);
                    if (p.x < 14 || p.x > L - 14 || p.y < 14 || p.y > A - 14 || DentroDeParede(p, 5f)) continue;
                    alvoBot = p;
                    break;
                }
            }
            Vector2 mov = alvoBot - posB;
            if (mov.magnitude > 2f) mov = mov.normalized; else mov = Vector2.zero;

            // desvia de tiro que vem na direção dele
            if (Time.time > desviarAte)
            {
                foreach (var t in tiros)
                {
                    if (!t.doJogador) continue;
                    Vector2 rel = posB - t.p;
                    if (rel.magnitude < 40f && Vector2.Dot(rel.normalized, t.v.normalized) > 0.9f && Random.value < Mathf.Lerp(0.25f, 0.75f, nivel))
                    {
                        desvio = new Vector2(-t.v.y, t.v.x).normalized * (Random.value < 0.5f ? 1f : -1f);
                        desviarAte = Time.time + 0.25f;
                        break;
                    }
                }
            }
            if (Time.time < desviarAte) mov = desvio;
            posB = Mover(posB, mov * Mathf.Lerp(52f, 80f, nivel) * dt);

            if (recargaB <= 0f && Visivel(posB, posJ))
            {
                float distancia = Vector2.Distance(posB, posJ);
                float vel = Mathf.Lerp(150f, 200f, nivel);
                Vector2 previsto = posJ + velJ * (distancia / vel) * Mathf.Lerp(0.2f, 0.9f, nivel);
                float erro = Mathf.Lerp(16f, 4f, nivel) * Mathf.Deg2Rad * Random.Range(-1f, 1f);
                Vector2 d = (previsto - posB).normalized;
                d = new Vector2(d.x * Mathf.Cos(erro) - d.y * Mathf.Sin(erro), d.x * Mathf.Sin(erro) + d.y * Mathf.Cos(erro));
                tiros.Add(new Tiro { p = posB, v = d * vel, doJogador = false });
                recargaB = Mathf.Lerp(0.8f, 0.42f, nivel) + Random.Range(0f, 0.2f);
            }

            // ---- tiros
            for (int i = tiros.Count - 1; i >= 0; i--)
            {
                var t = tiros[i];
                t.p += t.v * dt;
                tiros[i] = t;
                if (t.p.x < 6 || t.p.x > L - 6 || t.p.y < 6 || t.p.y > A - 6 || DentroDeParede(t.p, 0f)) { tiros.RemoveAt(i); continue; }
                Vector2 alvo = t.doJogador ? posB : posJ;
                if (Mathf.Abs(t.p.x - alvo.x) <= Meio + 1f && Mathf.Abs(t.p.y - alvo.y) <= Meio + 1f)
                {
                    tiros.RemoveAt(i);
                    MarcarPonto(t.doJogador);
                    return;
                }
            }
        }

        void MarcarPonto(bool doJogador)
        {
            if (doJogador) pontosJ++; else pontosB++;
            tiros.Clear();
            if (pontosJ >= pontosParaVencer || pontosB >= pontosParaVencer) { TerminarPartida(pontosJ > pontosB); return; }
            fase = Fase.Ponto;
            faseAte = Time.time + 0.9f;
        }

        void TerminarPartida(bool vitoria)
        {
            venceu = vitoria;
            fase = Fase.Fim;
            faseAte = Time.time + 2.2f;
            tiros.Clear();
            if (estado == null) return;
            estado.partidasVideogame++;
            estado.AvancarTempo(minutosPorPartida, true);
            if (!vitoria)
            {
                estado.AdicionarParanoia(1f, false);
                return;
            }
            string antes = Ranking(estado.vitoriasVideogame);
            estado.vitoriasVideogame++;
            string depois = Ranking(estado.vitoriasVideogame);
            if (estado.vitoriasVideogame == EstadoJogo.VitoriasParaPro)
                estado.Pensar("MESTRE. Top 100 do país. A equipe Vórtice mandou mensagem no site do ranking.", 6f);
            else if (antes != depois)
                estado.Pensar("Subi para " + depois + ". Faz anos que eu não era bom em alguma coisa que não fosse trabalho.", 5f);
            else
                estado.AdicionarParanoia(-2f, false);
        }

        // =====================================================================
        Vector2 Mover(Vector2 p, Vector2 delta)
        {
            var nx = new Vector2(Mathf.Clamp(p.x + delta.x, 8 + Meio, L - 8 - Meio), p.y);
            if (!DentroDeParede(nx, Meio)) p = nx;
            var ny = new Vector2(p.x, Mathf.Clamp(p.y + delta.y, 8 + Meio, A - 8 - Meio));
            if (!DentroDeParede(ny, Meio)) p = ny;
            return p;
        }

        bool DentroDeParede(Vector2 p, float margem)
        {
            foreach (var r in paredes)
                if (p.x > r.xMin - margem && p.x < r.xMax + margem && p.y > r.yMin - margem && p.y < r.yMax + margem) return true;
            return false;
        }

        bool Visivel(Vector2 a, Vector2 b)
        {
            float d = Vector2.Distance(a, b);
            int passos = Mathf.CeilToInt(d / 4f);
            for (int i = 1; i < passos; i++)
                if (DentroDeParede(Vector2.Lerp(a, b, i / (float)passos), 0f)) return false;
            return true;
        }

        Vector2 MouseNaTela(Mouse mouse)
        {
            if (imagem == null) return posB;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(imagem.rectTransform, mouse.position.ReadValue(), null, out var local);
            var r = imagem.rectTransform.rect;
            return new Vector2((local.x - r.xMin) / r.width * L, (local.y - r.yMin) / r.height * A);
        }

        // =====================================================================
        void Desenhar()
        {
            if (px == null) return;
            for (int y = 0; y < A; y++)
            for (int x = 0; x < L; x++)
                px[y * L + x] = (x % 16 == 0 || y % 16 == 0) ? corGrade : corFundo;

            Retangulo(0, 0, L, 6, corBorda);
            Retangulo(0, A - 6, L, 6, corBorda);
            Retangulo(0, 0, 6, A, corBorda);
            Retangulo(L - 6, 0, 6, A, corBorda);
            foreach (var r in paredes) Retangulo((int)r.x, (int)r.y, (int)r.width, (int)r.height, corParede);

            if (fase != Fase.Titulo)
            {
                bool piscaJ = fase == Fase.Ponto && Mathf.Repeat(Time.time * 8f, 1f) < 0.5f;
                if (!piscaJ) Retangulo((int)(posJ.x - Meio), (int)(posJ.y - Meio), 6, 6, corJogador);
                Retangulo((int)(posB.x - Meio), (int)(posB.y - Meio), 6, 6, corBot);
                foreach (var t in tiros) Retangulo((int)t.p.x - 1, (int)t.p.y - 1, 2, 2, t.doJogador ? corTiroJ : corTiroB);
            }
            else
            {
                // tela de título: os dois bonecos parados, frente a frente
                Retangulo(120, 87, 6, 6, corJogador);
                Retangulo(194, 87, 6, 6, corBot);
            }

            if (tela != null)
            {
                tela.SetPixels32(px);
                tela.Apply(false);
            }
        }

        void Retangulo(int x0, int y0, int w, int h, Color32 c)
        {
            int x1 = Mathf.Min(L, x0 + w), y1 = Mathf.Min(A, y0 + h);
            for (int y = Mathf.Max(0, y0); y < y1; y++)
            for (int x = Mathf.Max(0, x0); x < x1; x++)
                px[y * L + x] = c;
        }

        void AtualizarTextos()
        {
            if (placar == null || estado == null) return;
            placar.text = "<color=#50e8e4>VOCÊ " + pontosJ + "</color>   ×   <color=#f050c8>" + pontosB + " BOT-ÔMEGA</color>";
            rodape.text = "Ranking: <b>" + Ranking(estado.vitoriasVideogame) + "</b>  ·  " + estado.vitoriasVideogame + " vitória(s) em " + estado.partidasVideogame +
                          " partida(s)   ·   WASD mover · mouse mirar · clique ou Espaço atirar · Esc largar o controle";
            centro.text = fase switch
            {
                Fase.Titulo => "<size=44><b>NEON DUELO</b></size>\n\nclique para jogar uma partida (" + (int)minutosPorPartida + " min)\nquem fizer " + pontosParaVencer + " pontos vence",
                Fase.Ponto => pontosJ + " × " + pontosB,
                Fase.Fim => venceu ? "<size=40><color=#50e8e4><b>VITÓRIA</b></color></size>" : "<size=40><color=#f050c8><b>DERROTA</b></color></size>",
                _ => "",
            };
        }

        void Construir()
        {
            var fonte = UIKit.FonteNormal();
            var r = UIKit.CriarCanvas("UI_Videogame", 55, out raizUI);
            UIKit.Painel(r, "Escurecer", new Color(0f, 0f, 0f, 0.82f));
            var moldura = UIKit.Painel(r, "Moldura", UIKit.Cor("161616"));
            UIKit.Centro(moldura, 1004f, 614f);
            moldura.anchoredPosition = new Vector2(0f, 10f);
            imagem = UIKit.Imagem(moldura, "Jogo", tela);
            UIKit.Ancorar(imagem.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 22), new Vector2(-22, -52));
            placar = UIKit.Texto(moldura, fonte, "", 20, Color.white, TextAnchor.UpperCenter);
            UIKit.Ancorar(placar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0, -46), new Vector2(0, -16));
            centro = UIKit.Texto(moldura, fonte, "", 22, UIKit.Cor("dfe6ea"), TextAnchor.MiddleCenter);
            UIKit.Ancorar(centro.rectTransform, Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -40));
            rodape = UIKit.Texto(r, fonte, "", 14, UIKit.Cor("8a96a8"), TextAnchor.MiddleCenter);
            UIKit.Ancorar(rodape.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0, 14), new Vector2(0, 44));
        }
    }
}
