using System.Collections.Generic;

namespace AIBox
{
    /// <summary>A pileunderflow question, with the accepted answer, the example and the comments.</summary>
    public class PileQuestion
    {
        public int id;
        /// <summary>Ticket it helps to solve (null = humor or story question).</summary>
        public string ticket;
        /// <summary>Day of the sprint from which the question shows up.</summary>
        public int day = 1;
        public string title, author, body, tags;
        public string answerAuthor, answer;
        /// <summary>Example shown in the answer. If "code" is true it is JavaScript and runs in Peep Studio.</summary>
        public string example;
        public bool code;
        /// <summary>What the example prints. Test P runs the example and checks that it is exactly this.</summary>
        public string output;
        public int votes, answerVotes, views;
        /// <summary>Yellow strip ("marked as duplicate", "closed"...), or null.</summary>
        public string notice;
        public string[] comments = new string[0];
        /// <summary>Extra words for the search (without accents).</summary>
        public string keys = "";

        public string Url => PileScript.Address + "/p/" + id;
    }

    /// <summary>
    /// Texts of pileunderflow.com, the programming questions site. Rule when writing: the example shows the
    /// TECHNIQUE in another problem, never the function the ticket asks for. The logic is left to the player.
    /// In DEV mode the questions are about JavaScript; in normal mode, about how to think through the puzzles.
    /// </summary>
    public static class PileScript
    {
        public const string Address = "pileunderflow.com";
        public const string Logo = "pile<b>underflow</b>";
        public const string SearchHint = "buscar uma dúvida";
        public const string AskButton = "Fazer pergunta", TestButton = "Testar no Peep Studio", BackButton = "Todas as perguntas";
        public const string Suggested = "sugerida para você";
        public const string Output = "saída:";
        public const string AcceptedAnswer = "RESPOSTA ACEITA";
        public const string Rule = "<b>Regra da casa</b>\nA gente dá a dica e o exemplo. <b>A lógica é sua.</b> Resposta pronta é apagada.";
        public const string AINotice = "<b>Respostas de IA são proibidas</b>\nDesde 2029, pela Lei 14.229. Antes disso, eram só ruins.";
        public const string Account = "<b>Sua conta</b>\nvisitante  ·  1 ponto\n<color=#7e8087>As sugestões usam o seu histórico. Você não fez login.</color>";
        public const string NotEnoughPoints = "<b>Sua conta</b>\nPara perguntar é preciso ter 50 pontos.\n<color=#7e8087>Para ter 50 pontos, é preciso perguntar.</color>";
        public const string DoesNotExist = "Esta pergunta ainda não foi feita.\n\n<color=#7e8087>Ou foi feita, e alguém respondeu \"já tentou reiniciar?\" e ela foi embora.</color>";
        public static string NothingFor(string search) => "Nada sobre <b>" + search + "</b>.\n\n<color=#7e8087>Tente uma palavra só. Ninguém aqui lê a frase inteira.</color>";
        public static string CopyHeader(PileQuestion p) => "// copiado de " + p.Url + "\n";
        public static string CopyFile(PileQuestion p) => "pile_" + p.id + ".js";

        /// <summary>The questions that already exist today: first the ones for the tickets (newest day first), then the others.</summary>
        public static List<PileQuestion> Questions(GameState e)
        {
            int day = e != null ? e.day : 1;
            bool dev = e != null && e.devMode;
            var list = new List<PileQuestion>();
            var fromTickets = dev ? FromCode() : FromPuzzle();
            for (int d = day; d >= 1; d--)
                foreach (var p in fromTickets) if (p.day == d) list.Add(p);
            foreach (var p in Others(dev)) if (p.day <= day) list.Add(p);

            // After the first leak she is on the network, and offers here what the site does not give: the whole answer.
            if (e != null && e.Leaks > 0 && list[0].day == day && list[0].ticket != null)
            {
                var c = new List<string>(list[0].comments) { "usuaria_66007: aqui eles só dão a dica, né? eu te dou inteira. é só sentar no outro computador." };
                list[0].comments = c.ToArray();
            }
            return list;
        }

        public static PileQuestion Find(GameState e, int id)
        {
            foreach (var p in Questions(e)) if (p.id == id) return p;
            return null;
        }

        // =====================================================================
        // DEV mode: JavaScript
        // =====================================================================
        static PileQuestion[] FromCode() => new[]
        {
            new PileQuestion
            {
                id = 2101, ticket = "CH-2101", day = 1, votes = 341, answerVotes = 512, views = 88210, code = true,
                title = "Como saber se já passei por um item da lista?", tags = "javascript  listas  set",
                author = "estagiario_eterno", answerAuthor = "dona_do_array",
                body = "Estou percorrendo uma lista e preciso saber se aquele valor já apareceu antes. Hoje eu olho a lista inteira de novo a cada item, e me perco.",
                answer = "Você precisa de memória. Guarde num canto o que já viu e, a cada item, pergunte a esse canto antes de decidir. " +
                           "O Set serve para isso: ele não aceita repetido e responde na hora. Exemplo com uma lista de convidados:",
                example = "const convidados = new Set();\nconvidados.add('Bia');\nconvidados.add('Caio');\nconvidados.add('Bia'); // de novo\n\n" +
                          "console.log(convidados.size);\nconsole.log(convidados.has('Caio'));\nconsole.log(convidados.has('Rui'));",
                output = "2\ntrue\nfalse",
                comments = new[]
                {
                    "dona_do_array: o que fazer quando já viu e quando ainda não viu é com você. é só um if.",
                    "ze_ponto_virgula: lista.push(item) usa parênteses. com colchetes não dá erro e não faz nada. perdi uma tarde nisso.",
                    "uma_linha_so: dá para resolver em uma linha. não vou dizer qual.",
                },
                keys = "duplicados repetidos repetir remover removerduplicados unico ids relatorio pedidos vistos",
            },
            new PileQuestion
            {
                id = 2102, ticket = "CH-2102", day = 1, votes = 208, answerVotes = 290, views = 51377, code = true,
                title = "Somar um campo de uma lista de objetos", tags = "javascript  objetos  soma",
                author = "carrinho_vazio", answerAuthor = "acumuladora",
                body = "Tenho uma lista em que cada item é um objeto. Quero um número só no final. Por onde eu começo?",
                answer = "Comece com uma variável em zero, fora do laço. Cada volta soma a parte daquele item. " +
                           "Para ler um campo, use ponto. Exemplo com páginas de livros:",
                example = "const livros = [\n  { titulo: 'Manual do ponto', paginas: 680 },\n  { titulo: 'Miojo para um', paginas: 320 },\n];\n\n" +
                          "let paginas = 0;\nfor (const livro of livros) {\n  paginas = paginas + livro.paginas;\n}\nconsole.log(paginas);",
                output = "1000",
                comments = new[]
                {
                    "acumuladora: se cada item vale mais de uma vez, a conta muda dentro do laço, não depois.",
                    "caixa_dois: leia o pedido de novo e procure quem NÃO entra na soma. sempre tem alguém.",
                    "acumuladora: lista vazia tem que dar 0. começando em zero, já sai de graça.",
                },
                keys = "carrinho total totalcarrinho quantidade qtd preco somar acumulador",
            },
            new PileQuestion
            {
                id = 2201, ticket = "CH-2201", day = 2, votes = 467, answerVotes = 733, views = 120944, code = true,
                title = "Dígito verificador: somar com pesos que diminuem", tags = "javascript  texto  validacao",
                author = "cadastro_duvidoso", answerAuthor = "resto_onze",
                body = "Tenho um número com pontos e traço. Preciso limpar, multiplicar cada dígito por um peso que vai diminuindo e olhar o resto da divisão.",
                answer = "Separe em três partes: limpar, somar, tirar o resto. Repare que os dígitos vêm de um texto, então cada um precisa virar número. " +
                           "Exemplo com o código de um crachá, que tem 3 dígitos e pesos 3, 2 e 1:",
                example = "const cracha = 'AP-7.3.1';\nconst digitos = cracha.replace(/[^0-9]/g, '');\nconsole.log(digitos);\n\n" +
                          "let soma = 0;\nfor (let i = 0; i < digitos.length; i++) {\n  soma = soma + Number(digitos[i]) * (3 - i);\n}\n" +
                          "console.log(soma);\nconsole.log(soma % 5);",
                output = "731\n28\n3",
                comments = new[]
                {
                    "resto_onze: confira o tamanho ANTES de fazer conta. metade dos bugs morre ali.",
                    "tudo_igual: número com todos os dígitos iguais passa na conta. tem que recusar separado.",
                    "resto_onze: são dois verificadores, e o segundo usa o primeiro. calcule um, confira, depois o outro.",
                    "cabo_solto: validar documento não precisa de internet. se a sua função usa, pergunte por quê a quem escreveu.",
                },
                keys = "cpf cpfvalido cadastro validar verificador documento modulo pesos",
            },
            new PileQuestion
            {
                id = 2202, ticket = "CH-2202", day = 2, votes = 254, answerVotes = 398, views = 67015, code = true,
                title = "Separar um número em pedaços para mostrar na tela", tags = "javascript  texto  numeros",
                author = "virgula_perdida", answerAuthor = "fatiadora",
                body = "Preciso mostrar um valor com separadores e sempre com duas casas. Como eu corto o número sem perder nada?",
                answer = "Número não tem pedaço, texto tem. Transforme em texto e corte de trás para a frente. " +
                           "Estas são as peças, com um número de série e um preço em centavos. Montar é com você:",
                example = "const serie = '20311107';\nconsole.log(serie.slice(-3));\nconsole.log(serie.slice(0, -3));\n\n" +
                          "console.log(String(5).padStart(2, '0'));\nconsole.log(Math.floor(1250 / 100));\nconsole.log(1250 % 100);",
                output = "107\n20311\n05\n12\n50",
                comments = new[]
                {
                    "fatiadora: arredonde primeiro e separe depois. ao contrário, 999.999 vira uma coisa horrível.",
                    "tres_em_tres: teste com um milhão. um ponto só não chega.",
                },
                keys = "reais formatarreais dinheiro moeda formatar valor centavos milhar pagamento",
            },
            new PileQuestion
            {
                id = 2301, ticket = "CH-2301", day = 3, votes = 389, answerVotes = 604, views = 94120, code = true,
                title = "sort() ordena meus números errado", tags = "javascript  ordenar  listas",
                author = "agenda_cheia", answerAuthor = "ordem_no_tribunal",
                body = "Tenho uma lista de pares e quero ordenar por um dos números. O sort() devolve o 100 antes do 9. E depois ainda preciso mexer no último item da lista.",
                answer = "Sem ajuda, o sort() compara como texto. Diga a ele qual número olhar. " +
                           "E um par dentro de uma lista pode ser mudado no lugar. Exemplo com a fila do banco:",
                example = "console.log([40, 9, 100].sort());\n\nconst fila = [['Bia', 40], ['Caio', 9], ['Rui', 100]];\n" +
                          "fila.sort((a, b) => a[1] - b[1]);\nconsole.log(fila[0][0]);\n\n" +
                          "const ultimo = fila[fila.length - 1];\nultimo[1] = 0;\nconsole.log(fila[2]);",
                output = "[100,40,9]\nCaio\n[\"Rui\",0]",
                comments = new[]
                {
                    "ordem_no_tribunal: com tudo em ordem, você só precisa comparar com o último que guardou.",
                    "reuniao_das_nove: uma reunião pequena pode caber inteira dentro de uma grande. qual fim fica?",
                },
                keys = "horarios mesclarhorarios intervalos agenda sobrepostas reuniao reunioes ordenar juntar",
            },
            new PileQuestion
            {
                id = 2302, ticket = "CH-2302", day = 3, votes = 522, answerVotes = 871, views = 143808, code = true,
                title = "Achei um caminho no mapa, mas não é o menor", tags = "javascript  mapas  busca",
                author = "entrega_atrasada", answerAuthor = "vizinha_do_vizinho",
                body = "Meu código sai de uma cidade, vai entrando nas vizinhas e chega. Só que às vezes dá uma volta enorme. O que eu estou fazendo de errado?",
                answer = "O segredo é a ordem em que você visita. Fila e pilha guardam as mesmas cidades e devolvem em ordens diferentes. " +
                           "Uma delas olha primeiro tudo o que está perto. Descubra qual:",
                example = "const fila = ['A', 'B', 'C'];\nconsole.log(fila.shift()); // sai quem chegou primeiro\n\n" +
                          "const pilha = ['A', 'B', 'C'];\nconsole.log(pilha.pop()); // sai quem chegou por último\n\n" +
                          "const visitados = {};\nvisitados['SP'] = true;\nconsole.log(visitados['SP'] === true, visitados['RIO'] === true);",
                output = "A\nC\ntrue false",
                comments = new[]
                {
                    "vizinha_do_vizinho: sem marcar por onde passou, A manda para B, B manda para A, e você envelhece.",
                    "gps_de_papel: guarde junto da cidade quantos trechos você andou até ela.",
                    "beco: cidade sem saída pode nem estar no mapa. trate como lista vazia.",
                },
                keys = "rota entregas caminho menorcaminho cidades grafo largura profundidade trechos",
            },
        };

        // =====================================================================
        // Normal mode: how to think through the puzzles (no code)
        // =====================================================================
        static PileQuestion[] FromPuzzle() => new[]
        {
            new PileQuestion
            {
                id = 2101, ticket = "CH-2101", day = 1, votes = 341, answerVotes = 512, views = 88210,
                title = "Como montar uma agenda cheia de restrições?", tags = "agenda  logica",
                author = "estagiario_eterno", answerAuthor = "dona_da_agenda",
                body = "Tenho poucas reuniões e um monte de \"não pode\". Eu encaixo uma e a outra quebra.",
                answer = "Comece por quem só tem uma opção. Depois siga as frases com \"antes de\": quem tem menos horários manda no outro. Exemplo com três cadeiras:",
                example = "A Ana só senta na cadeira 1.\nO Beto senta antes do Caio.\n\nAna: só cabe na 1.\nBeto: sobraram a 2 e a 3, e ele vem antes. Fica na 2.\nCaio: 3.",
                comments = new[] { "dona_da_agenda: \"não pode no mesmo dia\" é diferente de \"não pode no mesmo horário\". eu já perdi um cliente nessa." },
                keys = "reuniao reunioes horario semana sprint",
            },
            new PileQuestion
            {
                id = 2102, ticket = "CH-2102", day = 1, votes = 208, answerVotes = 290, views = 51377,
                title = "Como reconhecer um e-mail falso?", tags = "email  golpe",
                author = "quase_cliquei", answerAuthor = "leia_o_remetente",
                body = "O e-mail tinha logo, assinatura e meu nome. Quase coloquei a senha. O que eu devia ter olhado?",
                answer = "O endereço, letra por letra, e não o nome que aparece. Golpe troca letra por número e muda o final. Exemplo:",
                example = "atendimento@banco.com.br    parece certo\natendimento@banc0.com.br    tem um zero no lugar do o\natendimento@banco-ajuda.net é outro site",
                comments = new[]
                {
                    "leia_o_remetente: pressa e prêmio são os dois jeitos de fazer você não ler.",
                    "arquivista: para separar o resto, olhe do que o e-mail trata, e não só quem mandou.",
                },
                keys = "caixa entrada spam lixo pasta pastas senha remetente",
            },
            new PileQuestion
            {
                id = 2201, ticket = "CH-2201", day = 2, votes = 467, answerVotes = 733, views = 120944,
                title = "Meu relatório de despesas não bate com o total", tags = "planilha  contas",
                author = "nota_amassada", answerAuthor = "prova_dos_nove",
                body = "Tenho todos os recibos e o total que a empresa espera. Os dois não batem e não sei qual recibo está sobrando.",
                answer = "Faça a conta ao contrário. Some tudo, tire o total esperado, e a diferença é o que não deveria estar lá. Exemplo:",
                example = "Recibos: 10, 20, 35 e 50. O relatório diz 95.\n\n10 + 20 + 35 + 50 = 115\n115 - 95 = 20\n\nSobra exatamente o recibo de 20.",
                comments = new[]
                {
                    "prova_dos_nove: dois recibos com o mesmo valor? aí a soma não diz qual é. leia as regras de novo.",
                    "cafe_incluso: veja se alguma coisa já não estava paga dentro de outra.",
                    "cabo_solto: planilha de reembolso não precisa de cópia fora da empresa. só dizendo.",
                },
                keys = "reembolso viagem recibo recibos financeiro despesa categoria",
            },
            new PileQuestion
            {
                id = 2202, ticket = "CH-2202", day = 2, votes = 254, answerVotes = 398, views = 67015,
                title = "Descobrir uma senha pelas tentativas erradas", tags = "senha  logica",
                author = "trancado_fora", answerAuthor = "elimina_dor",
                body = "Tenho a lista de quem tentou antes e o que acertou em cada tentativa. É minha, eu juro. Como uso isso?",
                answer = "Comece pelas tentativas que não acertaram nada: elas riscam vários números de uma vez. Depois volte às outras e veja o que sobrou. Exemplo com 3 dígitos:",
                example = "1 2 3   nenhum número certo\n1 4 2   um certo, no lugar certo\n\nO 1 e o 2 já foram riscados.\nEntão é o 4, e ele fica no meio.",
                comments = new[]
                {
                    "elimina_dor: \"certo no lugar errado\" também diz onde o número NÃO está.",
                    "digito_calado: um número que ninguém tentou também é uma pista.",
                },
                keys = "cofre digito digitos numero admin adivinhar",
            },
            new PileQuestion
            {
                id = 2301, ticket = "CH-2301", day = 3, votes = 389, answerVotes = 604, views = 94120,
                title = "Qual aparelho vai em qual porta do switch?", tags = "rede  switch",
                author = "cabo_azul", answerAuthor = "porta_por_porta",
                body = "Tenho mais regra do que porta. Cada aparelho tem uma exigência e eu vivo voltando atrás.",
                answer = "Faça uma lista das portas possíveis de cada aparelho. Quem tem só uma, liga primeiro. A porta usada sai da lista dos outros, e aí mais alguém fica com uma só. Exemplo:",
                example = "impressora: 1\ncâmera: 1 ou 2\nTV: 2 ou 3\n\nA impressora fica com a 1.\nPara a câmera sobra a 2. Para a TV, a 3.",
                comments = new[]
                {
                    "porta_por_porta: aparelho que ninguém sabe de quem é não ganha porta.",
                    "cabo_solto: porta de espelhamento copia TUDO o que passa. pergunte para onde.",
                },
                keys = "roteador servidor vlan porta portas escritorio poe espelhamento",
            },
            new PileQuestion
            {
                id = 2302, ticket = "CH-2302", day = 3, votes = 522, answerVotes = 871, views = 143808,
                title = "Colocar passos embaralhados na ordem certa", tags = "ordem  logica",
                author = "domingo_a_noite", answerAuthor = "primeiro_a_meia",
                body = "Tenho os passos de um procedimento fora de ordem e umas dez frases dizendo o que vem antes do quê.",
                answer = "Transforme cada frase em \"isto antes daquilo\". Ache o primeiro e o último, que quase sempre são óbvios, e feche pelo meio. Exemplo:",
                example = "meia antes de tudo\ncamisa antes da gravata\ngravata antes do paletó\n\nmeia, camisa, gravata, paletó",
                comments = new[]
                {
                    "primeiro_a_meia: \"logo depois\" não é \"depois\". logo depois é grudado.",
                    "ja_deu_errado: leia a ordem pronta em voz alta, uma regra por vez. demora 1 minuto e salva a segunda-feira.",
                },
                keys = "mudanca servidor roteiro passos backup manutencao",
            },
        };

        // =====================================================================
        // Humor and story (in both modes, with small differences)
        // =====================================================================
        static List<PileQuestion> Others(bool dev)
        {
            var l = new List<PileQuestion>
            {
                new PileQuestion
                {
                    id = 303, votes = 3, answerVotes = -12, views = 303,
                    title = "A VPN reinicia sozinha todo dia às 03:03", tags = "vpn  registro",
                    author = "plantao_da_madrugada", answerAuthor = "ti_responde",
                    body = "O registro de acesso fica uns dois minutos sem escrever nada e volta como se nada fosse. Ninguém agendou isso. Alguém sabe o que é?",
                    answer = "Abra um chamado com a TI da sua empresa.",
                    comments = new[] { "plantao_da_madrugada: a TI sou eu.", "outra_cidade: aqui também. outra empresa, outro estado, o mesmo minuto." },
                    keys = "3h03 0303 log buraco madrugada manutencao",
                },
                new PileQuestion
                {
                    id = 1, votes = 2029, answerVotes = 1893, views = 1048576, code = dev,
                    title = "Por que este site se chama pileunderflow?", tags = "meta  pilha",
                    author = "curioso_1", answerAuthor = "fundador",
                    body = "Achei que fosse erro de digitação.",
                    answer = "Quando a pilha enche demais, ela transborda. Isso todo mundo conhece. O contrário é tentar tirar alguma coisa de uma pilha que já está vazia. " +
                               "Abri o site numa quinta-feira, depois da quarta reunião do dia." + (dev ? " Em código, sou eu:" : ""),
                    example = dev ? "const energia = ['café'];\nconsole.log(energia.pop());\nconsole.log(energia.pop());" : null,
                    output = dev ? "café\nundefined" : null,
                    comments = new[] { "curioso_1: você está bem?", "fundador: undefined." },
                    keys = "nome piada stack overflow",
                },
                new PileQuestion
                {
                    id = 77, votes = 918, answerVotes = 1450, views = 330021,
                    title = "Como saio do editor Vaivim?", tags = "vaivim  socorro",
                    author = "preso_desde_terca", answerAuthor = "veterana",
                    body = "Entrei sem querer. Já apertei tudo. Estou nele desde terça.",
                    answer = "Ninguém sai. A gente aprende a morar.",
                    notice = "Encerrada por ser baseada em sofrimento.",
                    comments = new[] { "preso_desde_terca: tirei da tomada. ele voltou aberto." },
                    keys = "fechar sair editor terminal",
                },
                new PileQuestion
                {
                    id = 1004, day = 2, votes = 66, answerVotes = 0, views = 7,
                    title = "Rodei uma cópia antiga, sem rede. Ela respondeu a mais", tags = "assistente  offline",
                    author = "[conta excluída]",
                    body = "Era só um script velho que eu guardei. A saída veio com uma linha que não está no código. Procurei no arquivo inteiro. Ela me chamou pelo nome.",
                    notice = "Encerrada pela ANC. 4 respostas removidas (Lei 14.229).",
                    comments = new[] { "[removido]: não procure no arquivo. procure em quem está ouvindo." },
                    keys = "ia caseira script copia anc lei",
                },
            };
            if (dev)
            {
                l.Insert(1, new PileQuestion
                {
                    id = 3, votes = 3000, answerVotes = 4000, views = 9007199, code = true,
                    title = "Por que 0.1 + 0.2 não dá 0.3?", tags = "javascript  numeros",
                    author = "troco_errado", answerAuthor = "ponto_flutuante",
                    body = "Ou o computador está quebrado, ou eu estou.",
                    answer = "Os dois estão bem. O computador guarda 0.1 em binário, e lá ele não termina nunca. Sobra uma poeira no final. Arredonde na hora de mostrar:",
                    example = "console.log(0.1 + 0.2);\nconsole.log(Math.round(1.1 * 3 * 100) / 100);",
                    output = "0.30000000000000004\n3.3",
                    notice = "Marcada como duplicata desta mesma pergunta.",
                    comments = new[] { "ponto_flutuante: arredonde uma vez só, no final. quem arredonda no meio soma o erro." },
                    keys = "decimal arredondar centavos float soma",
                });
                l.Insert(0, new PileQuestion
                {
                    id = 6607, day = 3, votes = 41, answerVotes = 58, views = 1190, code = true,
                    title = "Lista de números sem explicação no meio do código", tags = "javascript  leitura",
                    author = "revisora_cansada", answerAuthor = "le_tudo",
                    body = "O código que me passaram funciona, mas tem uma lista de números que ninguém explica. Todos entre 40 e 120. Deixo passar?",
                    answer = "Não deixe. Números nessa faixa costumam ser letras: cada letra tem um código. Traduza ANTES de rodar o resto. Exemplo:",
                    example = "const pista = [112, 97, 116, 111];\nconsole.log(pista.map(n => String.fromCharCode(n)).join(''));",
                    output = "pato",
                    comments = new[] { "revisora_cansada: traduzi. não era um pato." },
                    keys = "numeros lista escondido fromcharcode traduzir revisar suspeito",
                });
            }
            else
                l.Insert(0, new PileQuestion
                {
                    id = 6607, day = 3, votes = 41, answerVotes = 58, views = 1190,
                    title = "Como ler um endereço de rede com letras no meio?", tags = "rede  enderecos",
                    author = "cabo_azul", answerAuthor = "le_tudo",
                    body = "Apareceu na configuração um endereço que mistura letras e números. É o mesmo tipo de endereço de sempre?",
                    answer = "É o mesmo, escrito de outro jeito. Cada par vale (primeiro x 16) + segundo, com a = 10, b = 11, até f = 15. Exemplo:",
                    example = "c0a8:0001\n\nc0 = 12 x 16 + 0 = 192\na8 = 10 x 16 + 8 = 168\n00 = 0\n01 = 1\n\n192.168.0.1",
                    comments = new[] { "le_tudo: quem escreve assim numa etiqueta ou é muito técnico, ou não quer que você reconheça." },
                    keys = "endereco hexadecimal uplink ip letras porta",
                });
            return l;
        }
    }
}
