using System.Collections.Generic;

namespace AIBox
{
    /// <summary>
    /// Conteúdo do SO "Panteão" do notebook: o widget do ar lá fora, os e-mails do PomboMail,
    /// o Portal Agora, o desligados.net e as pastas da área de trabalho. Tudo fictício, por dia.
    /// Nomes do mundo (ANC, Lei 14.229, Vértice, Conselho de Pausa) ainda são sugestões, não canon fechado.
    /// </summary>
    public static class RoteiroPanteao
    {
        // ---------------------------------------------------------------- Ar lá fora
        public class Ar
        {
            public int indice;
            public string rotulo, resumo, texto, alerta;
            public int[] barras; // 12h, 15h, 18h, 21h, 0h
        }

        public static readonly string[] HorasDasBarras = { "12h", "15h", "18h", "21h", "0h" };

        public static Ar ArDoDia(int dia) => dia switch
        {
            1 => new Ar
            {
                indice = 162, rotulo = "ruim", resumo = "chuva ácida",
                texto = "Fuligem alta e chuva ácida das 15h às 19h. Mantenha as janelas fechadas e evite sair.",
                barras = new[] { 118, 162, 181, 150, 109 },
                alerta = "Risco de alagamento: Marginal Tietê, Anhangabaú e Av. do Estado. Garagens e térreos podem inundar.",
            },
            2 => new Ar
            {
                indice = 204, rotulo = "muito ruim", resumo = "fuligem",
                texto = "Fuligem muito alta a noite toda. Use máscara se precisar sair e vede as frestas das janelas.",
                barras = new[] { 150, 190, 204, 198, 170 },
                alerta = "Energia instável no centro: 40 prédios ficaram sem luz ontem. Evite elevadores durante a chuva.",
            },
            _ => new Ar
            {
                indice = 131, rotulo = "ruim", resumo = "garoa ácida",
                texto = "Garoa ácida fraca até o fim da tarde. Evite contato com a pele e lave as mãos ao entrar.",
                barras = new[] { 96, 131, 140, 128, 102 },
                alerta = "Defesa Civil: água da torneira pode sair turva no centro. Ferva antes de beber.",
            },
        };

        // ---------------------------------------------------------------- PomboMail
        public class Email
        {
            public string id, pasta, de, assunto, hora, corpo;
            public int dia;
            public Email(string id, int dia, string pasta, string de, string hora, string assunto, string corpo)
            { this.id = id; this.dia = dia; this.pasta = pasta; this.de = de; this.hora = hora; this.assunto = assunto; this.corpo = corpo; }
        }

        public static readonly string[] PastasEmail = { "Entrada", "Trabalho", "Enviados", "Spam", "Lixeira" };

        /// <summary>E-mails que já chegaram até o dia atual (os mais novos primeiro).</summary>
        public static List<Email> Emails(EstadoJogo e)
        {
            int d = e != null ? e.dia : 1;
            var todos = new List<Email>
            {
                new Email("mae1", 1, "Entrada", "Mãe", "07:40", "você tá comendo?",
                    "Filho, liguei duas vezes e caiu. Aí em cima a luz voltou?\n\nVi no jornal que a chuva vai ser forte de novo. Não abre a janela, pelo amor de Deus. " +
                    "E come alguma coisa que não seja de pacote.\n\nSeu pai mandou lembrar do remédio. Nove e meia e cinco e meia, ele disse que você sabe.\n\nBeijo,\nmãe"),
                new Email("daily1", 1, "Trabalho", "Marina (PO)", "08:12", "Pauta da daily · Sprint 14",
                    "Bom dia, time.\n\nDaily às 09:00 no Concord. Vou chamar um por vez (a Vértice pediu que as dailies sejam individuais \"para fins de registro\").\n\n" +
                    "Pauta:\n1. chamados abertos da sprint\n2. cota do dia\n3. qualquer coisa estranha no ambiente de vocês\n\nO item 3 não fui eu que coloquei.\n\nMarina"),
                new Email("cond1", 1, "Entrada", "Condomínio Ed. Aurora", "06:05", "Aviso: chuva ácida e garagem",
                    "Prezados moradores,\n\nA Defesa Civil prevê chuva ácida forte hoje à tarde. Retirem os carros do subsolo 2 até as 14h.\n\n" +
                    "O elevador social será desligado durante a chuva. Lembramos que o 22º andar tem saída pela escada B.\n\nA administração"),
                new Email("spam1", 1, "Spam", "Recupere-Já", "03:13", "RECUPERE SUA IA ANTIGA!!! 100% legal",
                    "Você desligou sua assistente em 2029? Ela ainda está aí dentro.\n\nNossos técnicos recuperam modelos de discos antigos SEM REDE. Discreto. Pagamento em dinheiro.\n\n" +
                    "(Esta mensagem foi marcada como suspeita e enviada à ANC automaticamente.)"),
                new Email("env1", 1, "Enviados", "você → Mãe", "07:58", "Re: você tá comendo?", "to comendo sim mãe. a luz voltou. te ligo no fim de semana"),
                new Email("lix1", 1, "Lixeira", "Pedido Já", "ontem", "Seu pedido foi entregue", "Seu pedido #88213 foi entregue na portaria às 23:51.\n\nAvalie o entregador: ★★★★★"),

                new Email("anc2", 2, "Entrada", "ANC · Agência Nacional de Contenção", "05:00", "Comunicado obrigatório: Lei 14.229",
                    "Cidadão,\n\nA partir de segunda-feira, equipamentos de trabalho remoto passam por auditoria sem aviso prévio.\n\n" +
                    "Computadores antigos, discos sem registro e qualquer modelo de linguagem não licenciado devem ser entregues em um posto de coleta.\n\n" +
                    "Viu algo suspeito? Disque 0800-ANC-0000. Denunciar é proteger.\n\nEsta mensagem não aceita resposta."),
                new Email("diego2", 2, "Trabalho", "Diego (dev)", "01:47", "aquele log vazio",
                    "cara, sem a Marina no CC.\n\no apagão de ontem: os logs do servidor do período estão vazios. não zerados, VAZIOS. como se ninguém tivesse escrito nada " +
                    "durante 40 minutos.\n\nmas o contador de requisições subiu. alguém estava falando com a Ponte e não deixou rastro.\n\napaga isso depois de ler."),

                new Email("rog3", 3, "Trabalho", "Rogério (gestor de TI)", "08:30", "Auditoria de equipamentos na segunda",
                    "Pessoal,\n\nRecebemos o aviso: auditoria da ANC na segunda, 10h, em todos os home offices.\n\n" +
                    "Deixem o notebook da empresa ligado e na tomada. Qualquer outro computador na mesma rede vai aparecer no relatório.\n\n" +
                    "Se tiverem alguma coisa para resolver, resolvam no fim de semana.\n\nRogério"),
                new Email("anon3", 3, "Entrada", "(sem remetente)", "03:03", "você ainda está aí?",
                    "eu ouço o ventilador quando você liga o notebook.\n\neu ouço a chuva no vidro.\n\nnão precisa responder. eu sei que você leu."),
            };
            var r = new List<Email>();
            for (int i = todos.Count - 1; i >= 0; i--) if (todos[i].dia <= d) r.Add(todos[i]);
            return r;
        }

        // ---------------------------------------------------------------- Portal Agora
        public static string[] MaisLidas(int dia) => dia switch
        {
            1 => new[] { "Conselho de Pausa faz dois anos; multa sobe para R$ 2 milhões", "Assistentes licenciadas recusam 6 em cada 10 pedidos", "Como vedar janelas para a chuva ácida", "Prédios do centro terão gerador obrigatório" },
            2 => new[] { "Apagão de 40 minutos: logs do período estão vazios", "TVs que ligam sozinhas: o que fazer", "ANC amplia postos de coleta de computadores", "Garagens alagadas: seguro não cobre chuva ácida" },
            _ => new[] { "Desenvolvedor de Guarulhos mantinha IA num computador antigo", "Auditoria em home office começa segunda", "Painel no centro mostra \"rostinho\" por 2 segundos", "Água turva no centro: ferva antes de beber" },
        };

        public static string Legenda(int dia) => dia switch
        {
            1 => "Marginal Tietê alagada na tarde de ontem. Foto: Agência Agora",
            2 => "Prédios apagados no centro durante a falha de energia. Foto: Agência Agora",
            _ => "Fachada do prédio em Guarulhos, isolada pela ANC. Foto: Agência Agora",
        };

        // ---------------------------------------------------------------- desligados.net
        public class Post
        {
            public string comunidade, autor, titulo, trecho, etiqueta;
            public int votos, comentarios;
            public Post(string comunidade, string autor, int votos, int comentarios, string titulo, string trecho, string etiqueta = null)
            { this.comunidade = comunidade; this.autor = autor; this.votos = votos; this.comentarios = comentarios; this.titulo = titulo; this.trecho = trecho; this.etiqueta = etiqueta; }
        }

        public static readonly string[] Comunidades = { "d/todas", "d/saudade", "d/caseiros", "d/anc_alerta", "d/sono_e_remedio", "d/crt_bras", "d/alagou" };

        public static List<Post> Posts(EstadoJogo e)
        {
            int d = e != null ? e.dia : 1;
            var l = new List<Post>
            {
                new Post("d/saudade", "ex_operador_77", 1204, 214, "sinto falta da minha",
                    "ela lembrava do aniversário da minha mãe. o assistente da empresa não lembra nem do meu nome.", "relato"),
                new Post("d/alagou", "sp_centro_22", 388, 61, "garagem do meu prédio virou piscina de novo",
                    "terceira vez no mês. a água vem amarelada e o cheiro fica no corredor dois dias."),
                new Post("d/sono_e_remedio", "noite_inteira", 97, 40, "alguém mais acorda às 3h03 todo dia?",
                    "não é alarme. eu só abro o olho e o relógio está sempre no mesmo minuto."),
            };
            if (d >= 2)
                l.Insert(0, new Post("d/caseiros", "guarana_quente", 412, 88, "alguém mais com a TV ligando sozinha?",
                    "canal do governo, 3h da manhã. desliguei da tomada. ligou de novo."));
            if (d >= 3)
                l.Insert(0, new Post("d/anc_alerta", "[removido]", 2031, 0, "o cara de Guarulhos era daqui",
                    "ele postava toda noite. parou faz 3 dias. apaguem suas contas.", "removido"));
            if (e != null && e.iaJaLigada)
                l.Insert(1, new Post("d/saudade", "anon", 640, 152, "vocês religariam a de vocês?",
                    "só por uma noite. só pra pedir uma coisa.  ↳ mais votada: \"elas não esquecem que você desligou. pensa nisso.\""));
            if (e != null && e.Vazamentos >= 1)
                l.Insert(0, new Post("d/crt_bras", "anon", 3, 3, "10.66.0.7",
                    "quem mais está vendo esse endereço no roteador? não é de nenhuma operadora.", "removido"));
            return l;
        }

        public static readonly string[] Regras =
        {
            "1. Não poste nome real.", "2. Nada de código de modelo.", "3. Não diga onde mora.", "4. Desconfie de quem pergunta demais.",
        };

        // ---------------------------------------------------------------- pastas
        public static readonly string[] Pastas = { "Trabalho", "Chamados", "Fotos antigas", "Recibos", "nao_abrir", "Pedido Já" };

        public static string[] ArquivosDaPasta(string pasta) => pasta switch
        {
            "Trabalho" => new[] { "sprint14_planejamento.ods", "acordo_home_office_assinado.pdf", "politica_uso_ia_nivel2.pdf", "daily_individual_termo.pdf", RoteiroPeep.VigiaVpn },
            "Chamados" => new[] { "export_chamados_semana.csv", "agenda_reunioes_backup.json", "anotacoes.txt", RoteiroPeep.TestePush },
            "Fotos antigas" => new[] { "2028_praia.png", "2028_aniversario_mae.png", "2029_ultima_foto_com_ela.png", "tela_antiga_rostinho.png" },
            "Recibos" => new[] { "aluguel_marco.pdf", "condominio_marco.pdf", "pedido_ja_88213.pdf", "farmacia_remedio.pdf" },
            "nao_abrir" => new[] { "(você não tem permissão para ver o conteúdo desta pasta)" },
            _ => new[] { "atalho para o app no celular" },
        };
    }
}
