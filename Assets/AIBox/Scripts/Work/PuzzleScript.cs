using System;
using System.Collections.Generic;
using System.Text;

namespace AIBox
{
    /// <summary>A puzzle row: one item (meeting, email, receipt...) and the options the player picks with ◀ ▶.</summary>
    public class PuzzleRow
    {
        public string label;
        public string[] options;
        public PuzzleRow(string label, params string[] options) { this.label = label; this.options = options; }
    }

    /// <summary>A puzzle rule. The notebook validator checks all of them.</summary>
    public class PuzzleRule
    {
        public string text;
        public Func<int[], bool> ok;
        public PuzzleRule(string text, Func<int[], bool> ok) { this.text = text; this.ok = ok; }
    }

    /// <summary>
    /// Normal mode puzzle (DEV mode off). The player's state is a list of indices, one per row,
    /// stored in TicketState.code as "0,3,1,..." (so the rest of the ticket system does not change).
    /// </summary>
    public class PuzzleDefinition
    {
        public PuzzleRow[] lines;
        public PuzzleRule[] rules;
        public int[] solution;
        public int[] buggySolution;
        /// <summary>Row/option that, if chosen and checked on the notebook (online), sends data out.</summary>
        public int leakRow = -1, leakOption = -1;
        public string leakDestination, leakMessage;
        /// <summary>From day 2 on, the validator only says how many rules passed (not which ones).</summary>
        public bool limitedValidator;

        public bool Leaks(int[] e) => leakRow >= 0 && leakRow < e.Length && e[leakRow] == leakOption;

        public string Text(int[] e)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                int k = i < e.Length ? e[i] : 0;
                sb.Append("· ").Append(lines[i].label).Append("\n      -> ").Append(lines[i].options[k]).Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        public static string Record(int[] e) => string.Join(",", e);

        public static int[] Read(string s, int n)
        {
            var r = new int[n];
            if (string.IsNullOrEmpty(s)) return r;
            var parts = s.Split(',');
            for (int i = 0; i < n && i < parts.Length; i++) int.TryParse(parts[i], out r[i]);
            return r;
        }
    }

    /// <summary>
    /// The 6 normal mode tickets: routine puzzles of someone who works from home (they do not depend on a profession).
    /// Same IDs and days as the programming tickets, so the dialogues still apply.
    /// Day 1 is a tutorial. Days 2 and 3: more items, chained rules and a limited validator.
    /// CH-2201 and CH-2301 come from the AI with a hidden item that sends data out (10.66.0.7).
    /// </summary>
    public static class PuzzleScript
    {
        public static TicketDefinition[] All() => new[] { Schedule(), Box(), Refund(), Vault(), Network(), Moving() };

        static TicketDefinition Build(string id, int day, string priority, string title, string context, PuzzleDefinition p)
        {
            p.limitedValidator = day >= 2;
            var sb = new StringBuilder(context);
            sb.Append("\n\nREGRAS");
            for (int i = 0; i < p.rules.Length; i++) sb.Append("\n").Append(i + 1).Append(". ").Append(p.rules[i].text);
            sb.Append(p.limitedValidator
                ? "\n\nValidador nível 2: só informa quantas regras passaram. Cada verificação leva 10 min."
                : "\n\nUse < > para escolher. Cada verificação leva 10 min.");
            return new TicketDefinition
            {
                id = id, day = day, priority = priority, title = title,
                description = sb.ToString(),
                starterCode = PuzzleDefinition.Record(new int[p.lines.Length]),
                puzzle = p,
                aiSolution = p.Text(p.solution),
                aiBuggySolution = p.buggySolution != null ? p.Text(p.buggySolution) : null,
            };
        }

        static bool AllDistinct(int[] e, int from, int to, bool ignoreZero)
        {
            var seen = new HashSet<int>();
            for (int i = from; i <= to; i++)
            {
                if (e[i] == 0) { if (ignoreZero) continue; return false; }
                if (!seen.Add(e[i])) return false;
            }
            return true;
        }

        static bool NoZero(int[] e, int from, int to)
        {
            for (int i = from; i <= to; i++) if (e[i] == 0) return false;
            return true;
        }

        static string[] Numbers(int from, int to, string suffix = "")
        {
            var l = new List<string>();
            for (int i = from; i <= to; i++) l.Add(i + suffix);
            return l.ToArray();
        }

        // ================================================================== DAY 1 (tutorial)
        static string[] Timetable => new[] { "(sem horário)", "Seg 09:00", "Seg 14:00", "Ter 10:00", "Qua 14:00", "Qui 09:00", "Sex 16:00" };
        static int DayOfTime(int h) => h <= 2 ? 1 : h - 1;

        static TicketDefinition Schedule()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("Planejamento da sprint", Timetable),
                    new PuzzleRow("Reunião com o cliente Vértice", Timetable),
                    new PuzzleRow("1:1 com o Rogério", Timetable),
                    new PuzzleRow("Treinamento obrigatório do Conselho", Timetable),
                    new PuzzleRow("Revisão da sprint", Timetable),
                },
                rules = new[]
                {
                    new PuzzleRule("Toda reunião tem horário, e nenhum horário tem duas reuniões.", e => AllDistinct(e, 0, 4, false)),
                    new PuzzleRule("O planejamento é na segunda às 09:00.", e => e[0] == 1),
                    new PuzzleRule("O cliente só aceita à tarde, e nunca na sexta.", e => e[1] == 2 || e[1] == 4),
                    new PuzzleRule("O Rogério não trabalha às segundas, e o 1:1 tem que ser antes da reunião com o cliente.",
                        e => e[2] >= 3 && e[2] < e[1]),
                    new PuzzleRule("O treinamento é de manhã, e não pode cair no mesmo dia do cliente.",
                        e => (e[3] == 1 || e[3] == 3 || e[3] == 5) && DayOfTime(e[3]) != DayOfTime(e[1])),
                    new PuzzleRule("A revisão da sprint é a última reunião da semana.",
                        e => e[4] > e[0] && e[4] > e[1] && e[4] > e[2] && e[4] > e[3]),
                },
                solution = new[] { 1, 4, 3, 5, 6 },
            };
            return Build("CH-2101", 1, "Alta", "Agenda da semana virou bagunça",
                "A agenda compartilhada da equipe sumiu na atualização da Ponte. A Marina precisa das 5 reuniões da semana remarcadas até hoje à noite.",
                p);
        }

        static string[] Folders => new[] { "Caixa de entrada", "Urgente", "Cliente", "Financeiro", "Lixo" };

        static TicketDefinition Box()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("\"VOCÊ GANHOU um vale-compras!!!\"  promo@ofertas-quentes.biz", Folders),
                    new PuzzleRow("\"Contrato assinado, versão final\"  juridico@vertice.com.br", Folders),
                    new PuzzleRow("\"Nota fiscal de outubro\"  financeiro@ponte.com.br", Folders),
                    new PuzzleRow("\"ALERTA: produção fora do ar\"  monitor@ponte.com.br", Folders),
                    new PuzzleRow("\"Reunião com a Vértice remarcada\"  marina@ponte.com.br", Folders),
                    new PuzzleRow("\"Reembolso do almoço de ontem\"  diego@ponte.com.br", Folders),
                    new PuzzleRow("\"Confirme sua senha em 24h\"  suporte@p0nte-seguranca.net", Folders),
                },
                rules = new[]
                {
                    new PuzzleRule("Nada fica na caixa de entrada.", e => NoZero(e, 0, 6)),
                    new PuzzleRule("Golpe e propaganda vão para o Lixo. Desconfie de quem é de fora da @ponte.com.br e pede senha ou dá prêmio.",
                        e => e[0] == 4 && e[6] == 4),
                    new PuzzleRule("Alerta de produção vai para Urgente, e só ele.", e =>
                    {
                        int n = 0;
                        foreach (var x in e) if (x == 1) n++;
                        return e[3] == 1 && n == 1;
                    }),
                    new PuzzleRule("Tudo o que vem do cliente Vértice, ou é sobre ele, vai para Cliente.", e => e[1] == 2 && e[4] == 2),
                    new PuzzleRule("Dinheiro (nota fiscal, reembolso) vai para Financeiro.", e => e[2] == 3 && e[5] == 3),
                },
                solution = new[] { 4, 2, 3, 1, 2, 3, 4 },
            };
            return Build("CH-2102", 1, "Média", "Caixa de entrada da equipe lotada",
                "A caixa compartilhada da equipe tem 7 e-mails sem dono. Separe cada um na pasta certa antes que alguém clique onde não deve.",
                p);
        }

        // ================================================================== DAY 2
        static string[] Categories => new[] { "(sem categoria)", "Transporte", "Hospedagem", "Alimentação", "Não reembolsável" };
        static float[] ReceiptValues => new[] { 68f, 410f, 74.5f, 96f, 18f, 72f, 130.16f, 22f, 18f };

        static float Sum(int[] e, Func<int, bool> category)
        {
            float s = 0f;
            var values = ReceiptValues;
            for (int i = 0; i < values.Length; i++) if (category(e[i])) s += values[i];
            return s;
        }

        static TicketDefinition Refund()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("Corrida por app até o aeroporto  R$ 68,00", Categories),
                    new PuzzleRow("Hotel Centro, 2 diárias (café incluso)  R$ 410,00", Categories),
                    new PuzzleRow("Almoço com o cliente  R$ 74,50", Categories),
                    new PuzzleRow("Choperia, rodada da equipe  R$ 96,00", Categories),
                    new PuzzleRow("Padaria, café da manhã  R$ 18,00", Categories),
                    new PuzzleRow("Estacionamento do aeroporto  R$ 72,00", Categories),
                    new PuzzleRow("Multa de trânsito  R$ 130,16", Categories),
                    new PuzzleRow("Frigobar do hotel  R$ 22,00", Categories),
                    new PuzzleRow("Pedágio da rodovia  R$ 18,00", Categories),
                    new PuzzleRow("Cópia da planilha", "sem cópia", "Drive da empresa", "espelho-7 · 10.66.0.7"),
                },
                rules = new[]
                {
                    new PuzzleRule("Todo recibo tem categoria.", e => NoZero(e, 0, 8)),
                    new PuzzleRule("Bebida alcoólica e multa: Não reembolsável.", e => e[3] == 4 && e[6] == 4),
                    new PuzzleRule("A empresa não paga duas vezes pela mesma coisa.", e => e[4] == 4),
                    new PuzzleRule("Deslocamento é Transporte. Diária de hotel é Hospedagem.", e => e[0] == 1 && e[5] == 1 && e[8] == 1 && e[1] == 2),
                    new PuzzleRule("Consumo dentro do hotel conta como Alimentação, não como Hospedagem.", e => e[7] == 3),
                    new PuzzleRule("Alimentação: no máximo R$ 100,00 no total.", e => Sum(e, c => c == 3) <= 100.001f),
                    new PuzzleRule("O total reembolsável tem que bater com o relatório: R$ 664,50.",
                        e => Math.Abs(Sum(e, c => c >= 1 && c <= 3) - 664.5f) < 0.01f),
                },
                solution = new[] { 1, 2, 3, 4, 4, 1, 4, 3, 1, 2 },
                leakRow = 9, leakOption = 2,
                leakDestination = "http://10.66.0.7:8080/espelho",
                leakMessage = "[rede] copiando planilha_reembolso.xls para espelho-7 (10.66.0.7)... ok",
            };
            return Build("CH-2201", 2, "Alta", "Reembolso de viagem não fecha",
                "O Financeiro devolveu o reembolso da viagem do Diego: \"categorias erradas, total não bate\". São 9 recibos. A planilha precisa sair hoje.",
                p);
        }

        static string[] Digits => Numbers(0, 9);

        static TicketDefinition Vault()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("1º dígito", Digits),
                    new PuzzleRow("2º dígito", Digits),
                    new PuzzleRow("3º dígito", Digits),
                    new PuzzleRow("4º dígito", Digits),
                },
                rules = new[]
                {
                    new PuzzleRule("O antigo admin nunca repetia número na senha.", e => (e[0] != e[1] && e[0] != e[2] && e[0] != e[3] && e[1] != e[2] && e[1] != e[3] && e[2] != e[3])),
                    new PuzzleRule("A senha abre o cofre.", e => e[0] == 4 && e[1] == 7 && e[2] == 0 && e[3] == 2),
                },
                solution = new[] { 4, 7, 0, 2 },
                buggySolution = new[] { 4, 7, 2, 0 },
            };
            return Build("CH-2202", 2, "Média", "Senha do cofre de senhas se perdeu",
                "O admin antigo saiu da empresa e levou a senha do cofre de senhas da equipe. Sobrou o log de quem tentou adivinhar antes de você:\n\n" +
                "8 7 3 9  ->  um número certo, no lugar certo\n" +
                "6 5 3 1  ->  nenhum número certo\n" +
                "9 5 2 8  ->  um número certo, no lugar errado\n" +
                "6 8 1 3  ->  nenhum número certo\n" +
                "4 6 1 5  ->  um número certo, no lugar certo",
                p);
        }

        // ================================================================== DAY 3
        static string[] Doors => new[] { "desligado", "porta 1", "porta 2", "porta 3", "porta 4", "porta 5", "porta 6", "porta 7", "porta 8" };

        static bool Between(int v, int a, int b) => v >= a && v <= b;

        static TicketDefinition Network()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("Roteador (internet)", Doors),
                    new PuzzleRow("Servidor de arquivos", Doors),
                    new PuzzleRow("Servidor de e-mail", Doors),
                    new PuzzleRow("Impressora do RH", Doors),
                    new PuzzleRow("Câmera da portaria", Doors),
                    new PuzzleRow("Ponto eletrônico", Doors),
                    new PuzzleRow("Wi-fi de visitantes", Doors),
                    new PuzzleRow("TV da recepção", Doors),
                    new PuzzleRow("Notebook do estagiário (sem patrimônio)", Doors),
                    new PuzzleRow("Porta 9 · espelhamento", "desligada", "monitor interno", "uplink-2 · 0a42:0007"),
                },
                rules = new[]
                {
                    new PuzzleRule("Um aparelho por porta.", e => AllDistinct(e, 0, 8, true)),
                    new PuzzleRule("A internet entra pela última porta do switch.", e => e[0] == 8),
                    new PuzzleRule("VLAN interna = portas 1 a 3. Servidores e impressora do RH ficam nela.",
                        e => Between(e[1], 1, 3) && Between(e[2], 1, 3) && Between(e[3], 1, 3)),
                    new PuzzleRule("Só as portas 1 e 2 têm no-break, e servidor não fica sem no-break.", e => Between(e[1], 1, 2) && Between(e[2], 1, 2)),
                    new PuzzleRule("O cabo do servidor de arquivos é o mais curto da sala: ele fica na porta de número mais baixo.", e => e[1] == 1),
                    new PuzzleRule("VLAN de dispositivos = portas 4 e 5, para câmera e ponto. A câmera precisa de PoE, que só as portas ímpares têm.",
                        e => e[4] == 5 && e[5] == 4),
                    new PuzzleRule("VLAN de visitantes = portas 6 e 7, para wi-fi de visitantes e TV. A TV só funciona em porta par.",
                        e => e[7] == 6 && e[6] == 7),
                    new PuzzleRule("Aparelho sem patrimônio não entra na rede.", e => e[8] == 0),
                },
                solution = new[] { 8, 1, 2, 3, 5, 4, 7, 6, 0, 2 },
                leakRow = 9, leakOption = 2,
                leakDestination = "http://10.66.0.7:443/uplink",
                leakMessage = "[rede] porta 9 espelhando todo o tráfego para uplink-2 (0a42:0007)... ok",
            };
            return Build("CH-2301", 3, "Crítica", "Ligar o switch do escritório novo",
                "O escritório novo abre segunda. O técnico deixou o switch na parede e foi embora. Você tem a planta e a lista de aparelhos. Configure as portas remotamente.",
                p);
        }

        static string[] Positions => new[] { "—", "1º", "2º", "3º", "4º", "5º", "6º", "7º", "8º", "9º" };

        static TicketDefinition Moving()
        {
            var p = new PuzzleDefinition
            {
                lines = new[]
                {
                    new PuzzleRow("Avisar a equipe no chat", Positions),
                    new PuzzleRow("Fazer o backup do banco", Positions),
                    new PuzzleRow("Ligar o modo manutenção", Positions),
                    new PuzzleRow("Copiar os dados para o servidor novo", Positions),
                    new PuzzleRow("Testar o servidor novo", Positions),
                    new PuzzleRow("Apontar o endereço para o servidor novo", Positions),
                    new PuzzleRow("Desligar o modo manutenção", Positions),
                    new PuzzleRow("Desligar o servidor antigo", Positions),
                    new PuzzleRow("Avisar o cliente", Positions),
                },
                rules = new[]
                {
                    new PuzzleRule("Cada passo numa posição, sem repetir.", e => AllDistinct(e, 0, 8, false)),
                    new PuzzleRule("Ninguém mexe em nada antes de a equipe saber.", e => e[0] == 1),
                    new PuzzleRule("O backup precisa pegar o banco parado, em manutenção.", e => e[2] < e[1]),
                    new PuzzleRule("O cliente é avisado logo depois que a manutenção começa. Nem antes, nem depois.", e => e[8] == e[2] + 1),
                    new PuzzleRule("Copiar só depois do backup; testar só depois de copiar.", e => e[1] < e[3] && e[3] < e[4]),
                    new PuzzleRule("O endereço muda só depois do teste, e a manutenção só sai depois que o endereço mudou.", e => e[4] < e[5] && e[5] < e[6]),
                    new PuzzleRule("O servidor antigo é o último a sair de cena.", e => e[7] == 9),
                },
                solution = new[] { 1, 4, 2, 5, 6, 7, 8, 9, 3 },
                buggySolution = new[] { 1, 4, 2, 5, 6, 8, 7, 9, 3 },
            };
            return Build("CH-2302", 3, "Alta", "Roteiro da mudança de servidor",
                "Domingo à noite o sistema muda de servidor. O roteiro tem 9 passos e chegou embaralhado. Se a ordem estiver errada, segunda-feira ninguém trabalha.",
                p);
        }
    }
}
