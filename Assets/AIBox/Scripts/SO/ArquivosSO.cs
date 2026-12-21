using System.Collections.Generic;

namespace AIBox
{
    /// <summary>Uma pasta ou um arquivo do notebook.</summary>
    public class NoSO
    {
        public string nome, texto, senha;
        public bool pasta;
        public NoSO pai;
        public readonly List<NoSO> filhos = new List<NoSO>();
        /// <summary>Pasta com senha ainda não aberta.</summary>
        public bool Trancada => pasta && senha != null;

        public string Extensao
        {
            get { int i = nome.LastIndexOf('.'); return i < 0 ? "" : nome.Substring(i + 1).ToLowerInvariant(); }
        }
        public bool Texto => Extensao == "txt" || Extensao == "csv" || Extensao == "json" || Extensao == "md";

        public string Caminho => pai == null ? "/home/voce" : pai.Caminho + "/" + nome;

        /// <summary>Tamanho estável (o mesmo a cada partida), a partir do nome e do conteúdo.</summary>
        public string Tamanho
        {
            get
            {
                if (pasta) return filhos.Count + (filhos.Count == 1 ? " item" : " itens");
                int h = 17;
                foreach (char c in nome) h = h * 31 + c;
                h = h < 0 ? -h : h;
                int kb = Extensao switch
                {
                    "png" => 900 + h % 2400,
                    "pdf" => 60 + h % 400,
                    _ => texto != null ? 1 + texto.Length / 900 : 1 + h % 12,
                };
                return kb >= 1024 ? (kb / 1024f).ToString("0.0") + " MB" : kb + " KB";
            }
        }

        public NoSO Filho(string nome)
        {
            foreach (var f in filhos) if (f.nome == nome) return f;
            return null;
        }

        public NoSO Adicionar(NoSO n)
        {
            n.pai = this;
            filhos.Add(n);
            return n;
        }
    }

    /// <summary>
    /// Árvore de pastas e arquivos do notebook (/home/voce). Classe comum, um por notebook.
    /// Os nomes vêm do RoteiroPanteao; os textos dos arquivos ficam em RoteiroArquivos.
    /// </summary>
    public class SistemaArquivos
    {
        public NoSO Raiz { get; } = new NoSO { nome = "voce", pasta = true };
        /// <summary>O que foi para a Lixeira, com a pasta de onde saiu (para restaurar).</summary>
        public readonly List<NoSO> lixeira = new List<NoSO>();
        readonly Dictionary<NoSO, NoSO> origem = new Dictionary<NoSO, NoSO>();

        public SistemaArquivos()
        {
            foreach (var p in RoteiroPanteao.Pastas)
            {
                if (p == "Pedido Já") continue; // é um app do celular, não uma pasta
                var pasta = Raiz.Adicionar(new NoSO { nome = p, pasta = true });
                if (p == "nao_abrir")
                {
                    pasta.senha = RoteiroArquivos.SenhaNaoAbrir;
                    foreach (var (nome, texto) in RoteiroArquivos.NaoAbrir) pasta.Adicionar(new NoSO { nome = nome, texto = texto });
                    continue;
                }
                foreach (var a in RoteiroPanteao.ArquivosDaPasta(p))
                    pasta.Adicionar(new NoSO { nome = a, texto = RoteiroArquivos.Texto(a) });
            }
        }

        /// <summary>Acha um caminho relativo a /home/voce, como "Chamados/anotacoes.txt".</summary>
        public NoSO Achar(string caminho)
        {
            var atual = Raiz;
            if (string.IsNullOrEmpty(caminho)) return atual;
            foreach (var parte in caminho.Split('/'))
            {
                if (parte.Length == 0) continue;
                atual = atual?.Filho(parte);
            }
            return atual;
        }

        /// <summary>Tenta abrir uma pasta com senha. Certo: a pasta fica aberta para sempre.</summary>
        public bool Destrancar(NoSO pasta, string tentativa)
        {
            if (pasta == null || !pasta.Trancada || tentativa?.Trim() != pasta.senha) return false;
            pasta.senha = null;
            return true;
        }

        public void ParaLixeira(NoSO n)
        {
            if (n?.pai == null) return;
            origem[n] = n.pai;
            n.pai.filhos.Remove(n);
            n.pai = null;
            lixeira.Add(n);
        }

        public void Restaurar(NoSO n)
        {
            if (!lixeira.Remove(n)) return;
            var destino = origem.TryGetValue(n, out var o) ? o : Raiz;
            origem.Remove(n);
            destino.Adicionar(n);
        }
    }
}

