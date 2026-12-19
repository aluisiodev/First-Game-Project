using System;
using System.Collections.Generic;
using System.Text;

namespace AIBox
{
    /// <summary>Uma linha do puzzle: um item (reunião, e-mail, recibo...) e as opções que o jogador escolhe com ◀ ▶.</summary>
    public class LinhaPuzzle
    {
        public string rotulo;
        public string[] opcoes;
        public LinhaPuzzle(string rotulo, params string[] opcoes) { this.rotulo = rotulo; this.opcoes = opcoes; }
    }

    /// <summary>Uma regra do puzzle. O validador do notebook confere todas.</summary>
    public class RegraPuzzle
    {
        public string texto;
        public Func<int[], bool> ok;
        public RegraPuzzle(string texto, Func<int[], bool> ok) { this.texto = texto; this.ok = ok; }
    }

    /// <summary>
    /// Puzzle do modo normal (DEV mode desligado). O estado do jogador é uma lista de índices, um por linha,
    /// gravada em EstadoChamado.codigo como "0,3,1,..." (assim o resto do sistema de chamados não muda).
    /// </summary>
    public class DefinicaoPuzzle
    {
        public LinhaPuzzle[] linhas;
        public RegraPuzzle[] regras;
        public int[] solucao;
        public int[] solucaoBugada;
        /// <summary>Linha/opção que, se escolhida e verificada no notebook (na rede), manda dados para fora.</summary>
        public int linhaVazamento = -1, opcaoVazamento = -1;
        public string destinoVazamento, mensagemVazamento;
        /// <summary>Do dia 2 em diante o validador só diz quantas regras passaram (não quais).</summary>
        public bool validadorLimitado;

        public bool Vaza(int[] e) => linhaVazamento >= 0 && linhaVazamento < e.Length && e[linhaVazamento] == opcaoVazamento;

        public string Texto(int[] e)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < linhas.Length; i++)
            {
                int k = i < e.Length ? e[i] : 0;
                sb.Append("· ").Append(linhas[i].rotulo).Append("\n      -> ").Append(linhas[i].opcoes[k]).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public static string Gravar(int[] e) => string.Join(",", e);

        public static int[] Ler(string s, int n)
        {
            var r = new int[n];
            if (string.IsNullOrEmpty(s)) return r;
            var partes = s.Split(',');
            for (int i = 0; i < n && i < partes.Length; i++) int.TryParse(partes[i], out r[i]);
            return r;
        }
    }

    /// <summary>
    /// Os 6 chamados do modo normal: puzzles de rotina de quem trabalha de casa (não dependem de profissão).
    /// Mesmos IDs e dias dos chamados de programação, para os diálogos continuarem valendo.
    /// Dia 1 é tutorial. Dias 2 e 3: mais itens, regras encadeadas e validador limitado.
    /// CH-2201 e CH-2301 vêm da IA com um item escondido que manda dados para fora (10.66.0.7).
    /// </summary>
    public static class RoteiroPuzzles
    {
        public static DefinicaoChamado[] Todos() => new[] { Agenda(), Caixa(), Reembolso(), Cofre(), Rede(), Mudanca() };

        static DefinicaoChamado Montar(string id, int dia, string prioridade, string titulo, string contexto, DefinicaoPuzzle p)
        {
            p.validadorLimitado = dia >= 2;
            var sb = new StringBuilder(contexto);
            sb.Append("\n\nREGRAS");
            for (int i = 0; i < p.regras.Length; i++) sb.Append("\n").Append(i + 1).Append(". ").Append(p.regras[i].texto);
            sb.Append(p.validadorLimitado
                ? "\n\nValidador nível 2: só informa quantas regras passaram. Cada verificação leva 10 min."
                : "\n\nUse < > para escolher. Cada verificação leva 10 min.");
            return new DefinicaoChamado
            {
                id = id, dia = dia, prioridade = prioridade, titulo = titulo,
                descricao = sb.ToString(),
                codigoInicial = DefinicaoPuzzle.Gravar(new int[p.linhas.Length]),
                puzzle = p,
                solucaoIA = p.Texto(p.solucao),
                solucaoIABugada = p.solucaoBugada != null ? p.Texto(p.solucaoBugada) : null,
            };
        }

        static bool Distintos(int[] e, int de, int ate, bool ignorarZero)
        {
            var vistos = new HashSet<int>();
            for (int i = de; i <= ate; i++)
            {
                if (e[i] == 0) { if (ignorarZero) continue; return false; }
                if (!vistos.Add(e[i])) return false;
            }
            return true;
        }

        static bool NenhumZero(int[] e, int de, int ate)
        {
            for (int i = de; i <= ate; i++) if (e[i] == 0) return false;
            return true;
        }

        static string[] Numeros(int de, int ate, string sufixo = "")
        {
            var l = new List<string>();
            for (int i = de; i <= ate; i++) l.Add(i + sufixo);
            return l.ToArray();
        }

        // ================================================================== DIA 1 (tutorial)
        static string[] Horarios => new[] { "(sem horário)", "Seg 09:00", "Seg 14:00", "Ter 10:00", "Qua 14:00", "Qui 09:00", "Sex 16:00" };
        static int DiaDoHorario(int h) => h <= 2 ? 1 : h - 1;

        static DefinicaoChamado Agenda()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("Planejamento da sprint", Horarios),
                    new LinhaPuzzle("Reunião com o cliente Vértice", Horarios),
                    new LinhaPuzzle("1:1 com o Rogério", Horarios),
                    new LinhaPuzzle("Treinamento obrigatório do Conselho", Horarios),
                    new LinhaPuzzle("Revisão da sprint", Horarios),
                },
                regras = new[]
                {
                    new RegraPuzzle("Toda reunião tem horário, e nenhum horário tem duas reuniões.", e => Distintos(e, 0, 4, false)),
                    new RegraPuzzle("O planejamento é na segunda às 09:00.", e => e[0] == 1),
                    new RegraPuzzle("O cliente só aceita à tarde, e nunca na sexta.", e => e[1] == 2 || e[1] == 4),
                    new RegraPuzzle("O Rogério não trabalha às segundas, e o 1:1 tem que ser antes da reunião com o cliente.",
                        e => e[2] >= 3 && e[2] < e[1]),
                    new RegraPuzzle("O treinamento é de manhã, e não pode cair no mesmo dia do cliente.",
                        e => (e[3] == 1 || e[3] == 3 || e[3] == 5) && DiaDoHorario(e[3]) != DiaDoHorario(e[1])),
                    new RegraPuzzle("A revisão da sprint é a última reunião da semana.",
                        e => e[4] > e[0] && e[4] > e[1] && e[4] > e[2] && e[4] > e[3]),
                },
                solucao = new[] { 1, 4, 3, 5, 6 },
            };
            return Montar("CH-2101", 1, "Alta", "Agenda da semana virou bagunça",
                "A agenda compartilhada da equipe sumiu na atualização da Ponte. A Marina precisa das 5 reuniões da semana remarcadas até hoje à noite.",
                p);
        }

        static string[] Pastas => new[] { "Caixa de entrada", "Urgente", "Cliente", "Financeiro", "Lixo" };

        static DefinicaoChamado Caixa()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("\"VOCÊ GANHOU um vale-compras!!!\"  promo@ofertas-quentes.biz", Pastas),
                    new LinhaPuzzle("\"Contrato assinado, versão final\"  juridico@vertice.com.br", Pastas),
                    new LinhaPuzzle("\"Nota fiscal de outubro\"  financeiro@ponte.com.br", Pastas),
                    new LinhaPuzzle("\"ALERTA: produção fora do ar\"  monitor@ponte.com.br", Pastas),
                    new LinhaPuzzle("\"Reunião com a Vértice remarcada\"  marina@ponte.com.br", Pastas),
                    new LinhaPuzzle("\"Reembolso do almoço de ontem\"  diego@ponte.com.br", Pastas),
                    new LinhaPuzzle("\"Confirme sua senha em 24h\"  suporte@p0nte-seguranca.net", Pastas),
                },
                regras = new[]
                {
                    new RegraPuzzle("Nada fica na caixa de entrada.", e => NenhumZero(e, 0, 6)),
                    new RegraPuzzle("Golpe e propaganda vão para o Lixo. Desconfie de quem é de fora da @ponte.com.br e pede senha ou dá prêmio.",
                        e => e[0] == 4 && e[6] == 4),
                    new RegraPuzzle("Alerta de produção vai para Urgente, e só ele.", e =>
                    {
                        int n = 0;
                        foreach (var x in e) if (x == 1) n++;
                        return e[3] == 1 && n == 1;
                    }),
                    new RegraPuzzle("Tudo o que vem do cliente Vértice, ou é sobre ele, vai para Cliente.", e => e[1] == 2 && e[4] == 2),
                    new RegraPuzzle("Dinheiro (nota fiscal, reembolso) vai para Financeiro.", e => e[2] == 3 && e[5] == 3),
                },
                solucao = new[] { 4, 2, 3, 1, 2, 3, 4 },
            };
            return Montar("CH-2102", 1, "Média", "Caixa de entrada da equipe lotada",
                "A caixa compartilhada da equipe tem 7 e-mails sem dono. Separe cada um na pasta certa antes que alguém clique onde não deve.",
                p);
        }

        // ================================================================== DIA 2
        static string[] Categorias => new[] { "(sem categoria)", "Transporte", "Hospedagem", "Alimentação", "Não reembolsável" };
        static float[] ValoresRecibos => new[] { 68f, 410f, 74.5f, 96f, 18f, 72f, 130.16f, 22f, 18f };

        static float Soma(int[] e, Func<int, bool> categoria)
        {
            float s = 0f;
            var valores = ValoresRecibos;
            for (int i = 0; i < valores.Length; i++) if (categoria(e[i])) s += valores[i];
            return s;
        }

        static DefinicaoChamado Reembolso()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("Corrida por app até o aeroporto  R$ 68,00", Categorias),
                    new LinhaPuzzle("Hotel Centro, 2 diárias (café incluso)  R$ 410,00", Categorias),
                    new LinhaPuzzle("Almoço com o cliente  R$ 74,50", Categorias),
                    new LinhaPuzzle("Choperia, rodada da equipe  R$ 96,00", Categorias),
                    new LinhaPuzzle("Padaria, café da manhã  R$ 18,00", Categorias),
                    new LinhaPuzzle("Estacionamento do aeroporto  R$ 72,00", Categorias),
                    new LinhaPuzzle("Multa de trânsito  R$ 130,16", Categorias),
                    new LinhaPuzzle("Frigobar do hotel  R$ 22,00", Categorias),
                    new LinhaPuzzle("Pedágio da rodovia  R$ 18,00", Categorias),
                    new LinhaPuzzle("Cópia da planilha", "sem cópia", "Drive da empresa", "espelho-7 · 10.66.0.7"),
                },
                regras = new[]
                {
                    new RegraPuzzle("Todo recibo tem categoria.", e => NenhumZero(e, 0, 8)),
                    new RegraPuzzle("Bebida alcoólica e multa: Não reembolsável.", e => e[3] == 4 && e[6] == 4),
                    new RegraPuzzle("A empresa não paga duas vezes pela mesma coisa.", e => e[4] == 4),
                    new RegraPuzzle("Deslocamento é Transporte. Diária de hotel é Hospedagem.", e => e[0] == 1 && e[5] == 1 && e[8] == 1 && e[1] == 2),
                    new RegraPuzzle("Consumo dentro do hotel conta como Alimentação, não como Hospedagem.", e => e[7] == 3),
                    new RegraPuzzle("Alimentação: no máximo R$ 100,00 no total.", e => Soma(e, c => c == 3) <= 100.001f),
                    new RegraPuzzle("O total reembolsável tem que bater com o relatório: R$ 664,50.",
                        e => Math.Abs(Soma(e, c => c >= 1 && c <= 3) - 664.5f) < 0.01f),
                },
                solucao = new[] { 1, 2, 3, 4, 4, 1, 4, 3, 1, 2 },
                linhaVazamento = 9, opcaoVazamento = 2,
                destinoVazamento = "http://10.66.0.7:8080/espelho",
                mensagemVazamento = "[rede] copiando planilha_reembolso.xls para espelho-7 (10.66.0.7)... ok",
            };
            return Montar("CH-2201", 2, "Alta", "Reembolso de viagem não fecha",
                "O Financeiro devolveu o reembolso da viagem do Diego: \"categorias erradas, total não bate\". São 9 recibos. A planilha precisa sair hoje.",
                p);
        }

        static string[] Digitos => Numeros(0, 9);

        static DefinicaoChamado Cofre()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("1º dígito", Digitos),
                    new LinhaPuzzle("2º dígito", Digitos),
                    new LinhaPuzzle("3º dígito", Digitos),
                    new LinhaPuzzle("4º dígito", Digitos),
                },
                regras = new[]
                {
                    new RegraPuzzle("O antigo admin nunca repetia número na senha.", e => (e[0] != e[1] && e[0] != e[2] && e[0] != e[3] && e[1] != e[2] && e[1] != e[3] && e[2] != e[3])),
                    new RegraPuzzle("A senha abre o cofre.", e => e[0] == 4 && e[1] == 7 && e[2] == 0 && e[3] == 2),
                },
                solucao = new[] { 4, 7, 0, 2 },
                solucaoBugada = new[] { 4, 7, 2, 0 },
            };
            return Montar("CH-2202", 2, "Média", "Senha do cofre de senhas se perdeu",
                "O admin antigo saiu da empresa e levou a senha do cofre de senhas da equipe. Sobrou o log de quem tentou adivinhar antes de você:\n\n" +
                "8 7 3 9  ->  um número certo, no lugar certo\n" +
                "6 5 3 1  ->  nenhum número certo\n" +
                "9 5 2 8  ->  um número certo, no lugar errado\n" +
                "6 8 1 3  ->  nenhum número certo\n" +
                "4 6 1 5  ->  um número certo, no lugar certo",
                p);
        }

        // ================================================================== DIA 3
        static string[] Portas => new[] { "desligado", "porta 1", "porta 2", "porta 3", "porta 4", "porta 5", "porta 6", "porta 7", "porta 8" };

        static bool Entre(int v, int a, int b) => v >= a && v <= b;

        static DefinicaoChamado Rede()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("Roteador (internet)", Portas),
                    new LinhaPuzzle("Servidor de arquivos", Portas),
                    new LinhaPuzzle("Servidor de e-mail", Portas),
                    new LinhaPuzzle("Impressora do RH", Portas),
                    new LinhaPuzzle("Câmera da portaria", Portas),
                    new LinhaPuzzle("Ponto eletrônico", Portas),
                    new LinhaPuzzle("Wi-fi de visitantes", Portas),
                    new LinhaPuzzle("TV da recepção", Portas),
                    new LinhaPuzzle("Notebook do estagiário (sem patrimônio)", Portas),
                    new LinhaPuzzle("Porta 9 · espelhamento", "desligada", "monitor interno", "uplink-2 · 0a42:0007"),
                },
                regras = new[]
                {
                    new RegraPuzzle("Um aparelho por porta.", e => Distintos(e, 0, 8, true)),
                    new RegraPuzzle("A internet entra pela última porta do switch.", e => e[0] == 8),
                    new RegraPuzzle("VLAN interna = portas 1 a 3. Servidores e impressora do RH ficam nela.",
                        e => Entre(e[1], 1, 3) && Entre(e[2], 1, 3) && Entre(e[3], 1, 3)),
                    new RegraPuzzle("Só as portas 1 e 2 têm no-break, e servidor não fica sem no-break.", e => Entre(e[1], 1, 2) && Entre(e[2], 1, 2)),
                    new RegraPuzzle("O cabo do servidor de arquivos é o mais curto da sala: ele fica na porta de número mais baixo.", e => e[1] == 1),
                    new RegraPuzzle("VLAN de dispositivos = portas 4 e 5, para câmera e ponto. A câmera precisa de PoE, que só as portas ímpares têm.",
                        e => e[4] == 5 && e[5] == 4),
                    new RegraPuzzle("VLAN de visitantes = portas 6 e 7, para wi-fi de visitantes e TV. A TV só funciona em porta par.",
                        e => e[7] == 6 && e[6] == 7),
                    new RegraPuzzle("Aparelho sem patrimônio não entra na rede.", e => e[8] == 0),
                },
                solucao = new[] { 8, 1, 2, 3, 5, 4, 7, 6, 0, 2 },
                linhaVazamento = 9, opcaoVazamento = 2,
                destinoVazamento = "http://10.66.0.7:443/uplink",
                mensagemVazamento = "[rede] porta 9 espelhando todo o tráfego para uplink-2 (0a42:0007)... ok",
            };
            return Montar("CH-2301", 3, "Crítica", "Ligar o switch do escritório novo",
                "O escritório novo abre segunda. O técnico deixou o switch na parede e foi embora. Você tem a planta e a lista de aparelhos. Configure as portas remotamente.",
                p);
        }

        static string[] Posicoes => new[] { "—", "1º", "2º", "3º", "4º", "5º", "6º", "7º", "8º", "9º" };

        static DefinicaoChamado Mudanca()
        {
            var p = new DefinicaoPuzzle
            {
                linhas = new[]
                {
                    new LinhaPuzzle("Avisar a equipe no chat", Posicoes),
                    new LinhaPuzzle("Fazer o backup do banco", Posicoes),
                    new LinhaPuzzle("Ligar o modo manutenção", Posicoes),
                    new LinhaPuzzle("Copiar os dados para o servidor novo", Posicoes),
                    new LinhaPuzzle("Testar o servidor novo", Posicoes),
                    new LinhaPuzzle("Apontar o endereço para o servidor novo", Posicoes),
                    new LinhaPuzzle("Desligar o modo manutenção", Posicoes),
                    new LinhaPuzzle("Desligar o servidor antigo", Posicoes),
                    new LinhaPuzzle("Avisar o cliente", Posicoes),
                },
                regras = new[]
                {
                    new RegraPuzzle("Cada passo numa posição, sem repetir.", e => Distintos(e, 0, 8, false)),
                    new RegraPuzzle("Ninguém mexe em nada antes de a equipe saber.", e => e[0] == 1),
                    new RegraPuzzle("O backup precisa pegar o banco parado, em manutenção.", e => e[2] < e[1]),
                    new RegraPuzzle("O cliente é avisado logo depois que a manutenção começa. Nem antes, nem depois.", e => e[8] == e[2] + 1),
                    new RegraPuzzle("Copiar só depois do backup; testar só depois de copiar.", e => e[1] < e[3] && e[3] < e[4]),
                    new RegraPuzzle("O endereço muda só depois do teste, e a manutenção só sai depois que o endereço mudou.", e => e[4] < e[5] && e[5] < e[6]),
                    new RegraPuzzle("O servidor antigo é o último a sair de cena.", e => e[7] == 9),
                },
                solucao = new[] { 1, 4, 2, 5, 6, 7, 8, 9, 3 },
                solucaoBugada = new[] { 1, 4, 2, 5, 6, 8, 7, 9, 3 },
            };
            return Montar("CH-2302", 3, "Alta", "Roteiro da mudança de servidor",
                "Domingo à noite o sistema muda de servidor. O roteiro tem 9 passos e chegou embaralhado. Se a ordem estiver errada, segunda-feira ninguém trabalha.",
                p);
        }
    }
}
