using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AIBox
{
    /// <summary>
    /// Terminal do notebook (como o do aluOS): lê uma linha, roda o comando e escreve a resposta.
    /// Usa o mesmo SistemaArquivos do explorador, então destrancar uma pasta aqui também abre lá.
    /// Textos em RoteiroTerminal. Setas: histórico. Tab: completa. Enter: roda.
    /// </summary>
    public partial class NotebookTrabalho
    {
        const float TerminalL = 700f, TerminalA = 400f;
        const int MaxCaracteresTerminal = 9000; // um Text do uGUI aguenta 65 mil vértices (4 por letra)
        const string EnderecoDela = "10.66.0.7";

        Text terminalSaida, terminalPrompt;
        ScrollRect rolagemTerminal;
        InputField campoTerminal;
        NoSO terminalPasta;
        readonly StringBuilder terminalTexto = new StringBuilder();
        readonly List<string> terminalHistorico = new List<string>();
        int terminalPosicao;
        bool terminalFocar, terminalCursorFim;

        static readonly string[] comandosTerminal =
            { "ajuda", "ls", "cd", "cat", "pwd", "destrancar", "abrir", "ping", "vpn", "neofetch", "data", "limpar", "sair" };

        // =====================================================================
        // Montagem e laço
        // =====================================================================
        void MontarTerminal()
        {
            NovaJanela(App.Terminal, "Terminal", TerminalL, TerminalA, 1f, out var c);
            Color fundo = UIKit.Cor("0c1a1f"), letra = UIKit.Cor("d5e6e0");
            rolagemTerminal = UIKit.Rolagem(c, fundo, out var conteudo, 0);
            UIKit.Posicionar((RectTransform)rolagemTerminal.transform, 0f, 0f, TerminalL, TerminalA - 32f);
            terminalSaida = UIKit.Linha(conteudo, fonteMono, "", 17, letra);

            var linha = UIKit.Painel(c, "Linha", UIKit.Cor("10242b"));
            UIKit.Posicionar(linha, 0f, TerminalA - 32f, TerminalL, 32f);
            terminalPrompt = UIKit.Texto(linha, fonteMono, "", 17, UIKit.Cor("8fd6f2"), TextAnchor.MiddleLeft);
            campoTerminal = UIKit.Campo(linha, fonteMono, "", false, 17, new Color(0f, 0f, 0f, 0f), letra, letra, letra);
            UIKit.Ancorar(campoTerminal.textComponent.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 1), new Vector2(-4, -1));
            campoTerminal.textComponent.verticalOverflow = VerticalWrapMode.Overflow;
            campoTerminal.onSubmit.AddListener(RodarNoTerminal);

            terminalPasta = sistema.Raiz;
            terminalTexto.Clear();
            Escrever(RoteiroTerminal.Abertura);
            AtualizarPrompt();
        }

        /// <summary>A cada quadro: devolve o foco depois do Enter e lê setas e Tab enquanto se digita.</summary>
        void AtualizarTerminal()
        {
            if (campoTerminal == null || !gerenciador.Visivel(App.Terminal.ToString())) { terminalFocar = false; return; }
            if (terminalFocar) { terminalFocar = false; campoTerminal.ActivateInputField(); return; }
            if (terminalCursorFim) { terminalCursorFim = false; campoTerminal.MoveTextEnd(false); }
            var t = Keyboard.current;
            if (t == null || !campoTerminal.isFocused) return;
            if (t.upArrowKey.wasPressedThisFrame) AndarNoHistorico(-1);
            else if (t.downArrowKey.wasPressedThisFrame) AndarNoHistorico(1);
            else if (t.tabKey.wasPressedThisFrame) Completar();
        }

        void Escrever(string s)
        {
            terminalTexto.Append(s).Append('\n');
            // Corta pelas linhas mais antigas (as cores nunca passam de uma linha para a outra).
            while (terminalTexto.Length > MaxCaracteresTerminal)
            {
                int fim = 0;
                while (fim < terminalTexto.Length && terminalTexto[fim] != '\n') fim++;
                terminalTexto.Remove(0, Mathf.Min(fim + 1, terminalTexto.Length));
            }
            terminalSaida.text = terminalTexto.ToString();
            Canvas.ForceUpdateCanvases();
            rolagemTerminal.verticalNormalizedPosition = 0f;
        }

        string Prompt => RoteiroTerminal.Usuario + ":" + terminalPasta.Caminho.Replace(sistema.Raiz.Caminho, "~") + "$";

        void AtualizarPrompt()
        {
            terminalPrompt.text = Prompt;
            float l = terminalPrompt.preferredWidth + 6f;
            UIKit.Posicionar(terminalPrompt.rectTransform, 12f, 0f, l, 32f);
            UIKit.Posicionar((RectTransform)campoTerminal.transform, 12f + l, 0f, TerminalL - 24f - l, 32f);
        }

        void AndarNoHistorico(int passo)
        {
            if (terminalHistorico.Count == 0) return;
            terminalPosicao = Mathf.Clamp(terminalPosicao + passo, 0, terminalHistorico.Count);
            campoTerminal.text = terminalPosicao < terminalHistorico.Count ? terminalHistorico[terminalPosicao] : "";
            terminalCursorFim = true; // a seta também mexe no cursor: ele vai para o fim no próximo quadro
        }

        void Completar()
        {
            string linha = campoTerminal.text;
            int corte = linha.LastIndexOf(' ') + 1;
            string parte = linha.Substring(corte), pasta = "";
            var opcoes = new List<string>();
            if (corte == 0) opcoes.AddRange(comandosTerminal);
            else
            {
                int barra = parte.LastIndexOf('/');
                if (barra >= 0) { pasta = parte.Substring(0, barra + 1); parte = parte.Substring(barra + 1); }
                var no = AcharNoTerminal(pasta, out _);
                if (no != null && no.pasta && !no.Trancada) foreach (var f in no.filhos) opcoes.Add(f.nome + (f.pasta ? "/" : ""));
            }
            opcoes.RemoveAll(o => !o.StartsWith(parte, System.StringComparison.OrdinalIgnoreCase));
            if (opcoes.Count == 1)
            {
                campoTerminal.text = linha.Substring(0, corte) + pasta + opcoes[0] + (corte == 0 ? " " : "");
                terminalCursorFim = true;
            }
            else if (opcoes.Count > 1) Escrever(string.Join("  ", opcoes));
        }

        // =====================================================================
        // Comandos
        // =====================================================================

        /// <summary>Roda uma linha como se o jogador tivesse digitado (também usado pelo teste automático).</summary>
        public void RodarNoTerminal(string linha)
        {
            linha = (linha ?? "").Trim();
            campoTerminal.text = "";
            terminalFocar = true;
            // O que o jogador digita não pode virar rich text: "<" some da tela e quebraria as cores.
            linha = linha.Replace("<", "").Replace(">", "");
            Escrever("<color=#8fd6f2>" + Prompt + "</color> " + linha);
            if (linha.Length == 0) return;
            if (terminalHistorico.Count == 0 || terminalHistorico[terminalHistorico.Count - 1] != linha) terminalHistorico.Add(linha);
            terminalPosicao = terminalHistorico.Count;

            var p = linha.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string a = p.Length > 1 ? p[1] : "", resto = string.Join(" ", p, 1, p.Length - 1);
            switch (p[0].ToLowerInvariant())
            {
                case "ajuda": case "help":
                    foreach (var (cmd, desc) in RoteiroTerminal.Ajuda) Escrever(RoteiroTerminal.LinhaAjuda(cmd, desc));
                    break;
                case "ls": case "dir": Listar(a); break;
                case "cd": Entrar(a); break;
                case "cat": case "type": Mostrar(a); break;
                case "pwd": Escrever(terminalPasta.Caminho); break;
                case "destrancar": case "unlock": DestrancarNoTerminal(p); break;
                case "abrir": case "open": AbrirPeloTerminal(resto); break;
                case "ping": Ping(a.ToLowerInvariant()); break;
                case "vpn": Escrever(a == "status" ? RoteiroTerminal.Vpn : RoteiroTerminal.UsoVpn); break;
                case "neofetch":
                    Escrever(RoteiroTerminal.Neofetch(estado != null ? estado.Hora : "--:--", RoteiroPanteao.ArDoDia(DiaTerminal).indice));
                    break;
                case "data": case "date": Escrever(RoteiroTerminal.Data(RoteiroDias.NomeDia(DiaTerminal), estado != null ? estado.Hora : "--:--")); break;
                case "whoami": Escrever(RoteiroTerminal.QuemSou); break;
                case "echo": Escrever(resto); break;
                case "limpar": case "clear": case "cls": terminalTexto.Clear(); terminalSaida.text = ""; break;
                case "sair": case "exit": terminalFocar = false; FecharApp(App.Terminal); break;
                case "sudo": Escrever(RoteiroTerminal.Sudo); break;
                case "rm": case "del": Escrever(RoteiroTerminal.Rm); break;
                case "desligar": case "shutdown": Escrever(RoteiroTerminal.Desligar); break;
                case "cafe": case "café": Escrever(RoteiroTerminal.Cafe); break;
                case "quack": Escrever(RoteiroTerminal.Quack); break;
                case "hack": case "matrix": Escrever(RoteiroTerminal.Hack); break;
                case "oi": case "ola": case "olá": Escrever(RoteiroTerminal.Ola); break;
                default: Escrever(RoteiroTerminal.Desconhecido(p[0])); break;
            }
        }

        int DiaTerminal => estado != null ? estado.dia : 1;

        /// <summary>Resolve ~, /, .. e caminhos relativos. Uma pasta trancada no meio do caminho para a busca nela.</summary>
        NoSO AcharNoTerminal(string caminho, out bool trancada)
        {
            trancada = false;
            var no = terminalPasta;
            string raiz = sistema.Raiz.Caminho;
            if (caminho.StartsWith("~")) { no = sistema.Raiz; caminho = caminho.Substring(1); }
            else if (caminho == raiz || caminho.StartsWith(raiz + "/")) { no = sistema.Raiz; caminho = caminho.Substring(raiz.Length); }
            else if (caminho.StartsWith("/")) return null;
            foreach (var parte in caminho.Split('/'))
            {
                if (parte.Length == 0 || parte == ".") continue;
                if (parte == "..") { no = no.pai ?? no; continue; }
                if (no.Trancada) { trancada = true; return no; }
                no = no.Filho(parte);
                if (no == null) return null;
            }
            return no;
        }

        void Listar(string alvo)
        {
            var no = AcharNoTerminal(alvo, out bool trancada);
            if (no == null) { Escrever(RoteiroTerminal.NaoEncontrado(alvo)); return; }
            if (trancada || no.Trancada) { Escrever(RoteiroTerminal.Trancada(no.nome)); return; }
            if (!no.pasta) { Escrever(no.nome + "   " + no.Tamanho); return; }
            if (no.filhos.Count == 0) { Escrever(RoteiroTerminal.PastaVazia); return; }
            foreach (var f in no.filhos)
                Escrever(f.pasta ? RoteiroTerminal.NomePasta(f.nome, f.Trancada) : f.nome.PadRight(32) + f.Tamanho);
        }

        void Entrar(string alvo)
        {
            var no = alvo.Length == 0 ? sistema.Raiz : AcharNoTerminal(alvo, out _);
            if (no == null) Escrever(RoteiroTerminal.NaoEncontrado(alvo));
            else if (!no.pasta) Escrever(RoteiroTerminal.NaoEPasta(alvo));
            else if (no.Trancada) Escrever(RoteiroTerminal.Trancada(no.nome));
            else { terminalPasta = no; AtualizarPrompt(); }
        }

        void Mostrar(string alvo)
        {
            var no = AcharNoTerminal(alvo, out bool trancada);
            if (no == null) Escrever(RoteiroTerminal.NaoEncontrado(alvo));
            else if (trancada || no.Trancada) Escrever(RoteiroTerminal.Trancada(no.nome));
            else if (no.pasta) Escrever(RoteiroTerminal.EPasta(alvo.Length == 0 ? "~" : alvo));
            else Escrever(no.texto ?? RoteiroTerminal.SemPrevia(no.nome));
        }

        void DestrancarNoTerminal(string[] p)
        {
            if (p.Length < 3) { Escrever(RoteiroTerminal.UsoDestrancar); return; }
            var no = AcharNoTerminal(p[1], out _);
            if (no == null) Escrever(RoteiroTerminal.NaoEncontrado(p[1]));
            else if (!no.Trancada) Escrever(RoteiroTerminal.JaAberta);
            else if (!sistema.Destrancar(no, p[2])) Escrever(RoteiroTerminal.SenhaErrada);
            else
            {
                Escrever(RoteiroTerminal.Destrancada(no.nome));
                if (pastaAtual == no) IrPara(no); // o explorador estava parado na tela de senha
            }
        }

        void AbrirPeloTerminal(string alvo)
        {
            if (alvo.Length == 0) { Escrever(RoteiroTerminal.UsoAbrir); return; }
            System.Action abrir = alvo.ToLowerInvariant() switch
            {
                "concord" => () => AbrirApp(App.Concord),
                "pombomail" => () => AbrirApp(App.PomboMail),
                "kez" => () => AbrirApp(App.Navegador),
                "pastas" => () => AbrirApp(App.Pastas),
                "peep" => () => AbrirApp(App.Peep),
                "pedido" => AbrirCelular,
                _ => null,
            };
            if (abrir == null)
            {
                var no = AcharNoTerminal(alvo, out bool trancada);
                if (no == null) { Escrever(RoteiroTerminal.NaoEncontrado(alvo)); return; }
                if (trancada) { Escrever(RoteiroTerminal.Trancada(no.nome)); return; }
                if (no.pasta) abrir = () => { AbrirApp(App.Pastas, false); IrPara(no); }; // trancada: o explorador pede a senha
                else abrir = () => AbrirItem(no);
            }
            Escrever(RoteiroTerminal.Abrindo(alvo));
            terminalFocar = false; // o app aberto fica na frente
            abrir();
        }

        void Ping(string host)
        {
            if (host.Length == 0) { Escrever(RoteiroTerminal.UsoPing); return; }
            if (host == EnderecoDela)
            {
                // Antes do primeiro vazamento não há ninguém. Depois, quem responde está no quarto.
                bool nela = estado != null && estado.Vazamentos > 0;
                for (int i = 1; i <= (nela ? 4 : 3); i++) Escrever(nela ? RoteiroTerminal.PingPerto(host, i) : RoteiroTerminal.PingSemResposta(i));
                Escrever(nela ? RoteiroTerminal.PingMuitoPerto : RoteiroTerminal.PingNinguem);
                return;
            }
            if (host == "localhost" || host == "127.0.0.1" || host == "172.16.4.17" || CompiladorJS.HostEmpresa.EndsWith("//" + host))
            {
                for (int i = 1; i <= 3; i++) Escrever(RoteiroTerminal.PingResposta(host, 11 + (i * 7) % 5, i));
                Escrever(RoteiroTerminal.PingOk);
                return;
            }
            Escrever(RoteiroTerminal.PingBloqueado(host));
        }
    }
}
