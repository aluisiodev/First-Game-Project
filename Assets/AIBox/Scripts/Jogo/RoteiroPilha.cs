using System.Collections.Generic;

namespace AIBox
{
    /// <summary>Uma pergunta do pileunderflow, com a resposta aceita, o exemplo e os comentários.</summary>
    public class PerguntaPilha
    {
        public int id;
        /// <summary>Chamado que ela ajuda a resolver (null = pergunta de humor ou de história).</summary>
        public string chamado;
        /// <summary>Dia da sprint em que a pergunta passa a aparecer.</summary>
        public int dia = 1;
        public string titulo, autor, corpo, etiquetas;
        public string autorResposta, resposta;
        /// <summary>Exemplo mostrado na resposta. Se "codigo" for true é JavaScript e roda no Peep Studio.</summary>
        public string exemplo;
        public bool codigo;
        /// <summary>O que o exemplo escreve. O teste P executa o exemplo e confere que é exatamente isto.</summary>
        public string saida;
        public int votos, votosResposta, vistas;
        /// <summary>Faixa amarela ("marcada como duplicata", "encerrada"...), ou null.</summary>
        public string aviso;
        public string[] comentarios = new string[0];
        /// <summary>Palavras a mais para a busca (sem acento).</summary>
        public string chaves = "";

        public string Url => RoteiroPilha.Endereco + "/p/" + id;
    }

    /// <summary>
    /// Textos do pileunderflow.com, o site de perguntas de programação. Regra ao escrever: o exemplo mostra a
    /// TÉCNICA em outro problema, e nunca a função que o chamado pede. A lógica fica com o jogador.
    /// No DEV mode as perguntas são de JavaScript; no modo normal, de como raciocinar nos puzzles.
    /// </summary>
    public static class RoteiroPilha
    {
        public const string Endereco = "pileunderflow.com";
        public const string Logo = "pile<b>underflow</b>";
        public const string DicaBusca = "buscar uma dúvida";
        public const string BotaoPerguntar = "Fazer pergunta", BotaoTestar = "Testar no Peep Studio", BotaoVoltar = "Todas as perguntas";
        public const string Sugerida = "sugerida para você";
        public const string Saida = "saída:";
        public const string RespostaAceita = "RESPOSTA ACEITA";
        public const string Regra = "<b>Regra da casa</b>\nA gente dá a dica e o exemplo. <b>A lógica é sua.</b> Resposta pronta é apagada.";
        public const string AvisoIA = "<b>Respostas de IA são proibidas</b>\nDesde 2029, pela Lei 14.229. Antes disso, eram só ruins.";
        public const string Conta = "<b>Sua conta</b>\nvisitante  ·  1 ponto\n<color=#7e8087>As sugestões usam o seu histórico. Você não fez login.</color>";
        public const string SemPontos = "<b>Sua conta</b>\nPara perguntar é preciso ter 50 pontos.\n<color=#7e8087>Para ter 50 pontos, é preciso perguntar.</color>";
        public const string NaoExiste = "Esta pergunta ainda não foi feita.\n\n<color=#7e8087>Ou foi feita, e alguém respondeu \"já tentou reiniciar?\" e ela foi embora.</color>";
        public static string NadaPara(string busca) => "Nada sobre <b>" + busca + "</b>.\n\n<color=#7e8087>Tente uma palavra só. Ninguém aqui lê a frase inteira.</color>";
        public static string CabecalhoCopia(PerguntaPilha p) => "// copiado de " + p.Url + "\n";
        public static string ArquivoCopia(PerguntaPilha p) => "pilha_" + p.id + ".js";

        /// <summary>As perguntas que já existem hoje: primeiro as dos chamados (o dia mais novo antes), depois as outras.</summary>
        public static List<PerguntaPilha> Perguntas(EstadoJogo e)
        {
            int dia = e != null ? e.dia : 1;
            bool dev = e != null && e.modoDev;
            var lista = new List<PerguntaPilha>();
            var dosChamados = dev ? DeCodigo() : DePuzzle();
            for (int d = dia; d >= 1; d--)
                foreach (var p in dosChamados) if (p.dia == d) lista.Add(p);
            foreach (var p in Outras(dev)) if (p.dia <= dia) lista.Add(p);

            // Depois do primeiro vazamento ela está na rede, e oferece aqui o que o site não dá: a resposta inteira.
            if (e != null && e.Vazamentos > 0 && lista[0].dia == dia && lista[0].chamado != null)
            {
                var c = new List<string>(lista[0].comentarios) { "usuaria_66007: aqui eles só dão a dica, né? eu te dou inteira. é só sentar no outro computador." };
                lista[0].comentarios = c.ToArray();
            }
            return lista;
        }

        public static PerguntaPilha Achar(EstadoJogo e, int id)
        {
            foreach (var p in Perguntas(e)) if (p.id == id) return p;
            return null;
        }

        // =====================================================================
        // DEV mode: JavaScript
        // =====================================================================
        static PerguntaPilha[] DeCodigo() => new[]
        {
            new PerguntaPilha
            {
                id = 2101, chamado = "CH-2101", dia = 1, votos = 341, votosResposta = 512, vistas = 88210, codigo = true,
                titulo = "Como saber se já passei por um item da lista?", etiquetas = "javascript  listas  set",
                autor = "estagiario_eterno", autorResposta = "dona_do_array",
                corpo = "Estou percorrendo uma lista e preciso saber se aquele valor já apareceu antes. Hoje eu olho a lista inteira de novo a cada item, e me perco.",
                resposta = "Você precisa de memória. Guarde num canto o que já viu e, a cada item, pergunte a esse canto antes de decidir. " +
                           "O Set serve para isso: ele não aceita repetido e responde na hora. Exemplo com uma lista de convidados:",
                exemplo = "const convidados = new Set();\nconvidados.add('Bia');\nconvidados.add('Caio');\nconvidados.add('Bia'); // de novo\n\n" +
                          "console.log(convidados.size);\nconsole.log(convidados.has('Caio'));\nconsole.log(convidados.has('Rui'));",
                saida = "2\ntrue\nfalse",
                comentarios = new[]
                {
                    "dona_do_array: o que fazer quando já viu e quando ainda não viu é com você. é só um if.",
                    "ze_ponto_virgula: lista.push(item) usa parênteses. com colchetes não dá erro e não faz nada. perdi uma tarde nisso.",
                    "uma_linha_so: dá para resolver em uma linha. não vou dizer qual.",
                },
                chaves = "duplicados repetidos repetir remover removerduplicados unico ids relatorio pedidos vistos",
            },
            new PerguntaPilha
            {
                id = 2102, chamado = "CH-2102", dia = 1, votos = 208, votosResposta = 290, vistas = 51377, codigo = true,
                titulo = "Somar um campo de uma lista de objetos", etiquetas = "javascript  objetos  soma",
                autor = "carrinho_vazio", autorResposta = "acumuladora",
                corpo = "Tenho uma lista em que cada item é um objeto. Quero um número só no final. Por onde eu começo?",
                resposta = "Comece com uma variável em zero, fora do laço. Cada volta soma a parte daquele item. " +
                           "Para ler um campo, use ponto. Exemplo com páginas de livros:",
                exemplo = "const livros = [\n  { titulo: 'Manual do ponto', paginas: 680 },\n  { titulo: 'Miojo para um', paginas: 320 },\n];\n\n" +
                          "let paginas = 0;\nfor (const livro of livros) {\n  paginas = paginas + livro.paginas;\n}\nconsole.log(paginas);",
                saida = "1000",
                comentarios = new[]
                {
                    "acumuladora: se cada item vale mais de uma vez, a conta muda dentro do laço, não depois.",
                    "caixa_dois: leia o pedido de novo e procure quem NÃO entra na soma. sempre tem alguém.",
                    "acumuladora: lista vazia tem que dar 0. começando em zero, já sai de graça.",
                },
                chaves = "carrinho total totalcarrinho quantidade qtd preco somar acumulador",
            },
            new PerguntaPilha
            {
                id = 2201, chamado = "CH-2201", dia = 2, votos = 467, votosResposta = 733, vistas = 120944, codigo = true,
                titulo = "Dígito verificador: somar com pesos que diminuem", etiquetas = "javascript  texto  validacao",
                autor = "cadastro_duvidoso", autorResposta = "resto_onze",
                corpo = "Tenho um número com pontos e traço. Preciso limpar, multiplicar cada dígito por um peso que vai diminuindo e olhar o resto da divisão.",
                resposta = "Separe em três partes: limpar, somar, tirar o resto. Repare que os dígitos vêm de um texto, então cada um precisa virar número. " +
                           "Exemplo com o código de um crachá, que tem 3 dígitos e pesos 3, 2 e 1:",
                exemplo = "const cracha = 'AP-7.3.1';\nconst digitos = cracha.replace(/[^0-9]/g, '');\nconsole.log(digitos);\n\n" +
                          "let soma = 0;\nfor (let i = 0; i < digitos.length; i++) {\n  soma = soma + Number(digitos[i]) * (3 - i);\n}\n" +
                          "console.log(soma);\nconsole.log(soma % 5);",
                saida = "731\n28\n3",
                comentarios = new[]
                {
                    "resto_onze: confira o tamanho ANTES de fazer conta. metade dos bugs morre ali.",
                    "tudo_igual: número com todos os dígitos iguais passa na conta. tem que recusar separado.",
                    "resto_onze: são dois verificadores, e o segundo usa o primeiro. calcule um, confira, depois o outro.",
                    "cabo_solto: validar documento não precisa de internet. se a sua função usa, pergunte por quê a quem escreveu.",
                },
                chaves = "cpf cpfvalido cadastro validar verificador documento modulo pesos",
            },
            new PerguntaPilha
            {
                id = 2202, chamado = "CH-2202", dia = 2, votos = 254, votosResposta = 398, vistas = 67015, codigo = true,
                titulo = "Separar um número em pedaços para mostrar na tela", etiquetas = "javascript  texto  numeros",
                autor = "virgula_perdida", autorResposta = "fatiadora",
                corpo = "Preciso mostrar um valor com separadores e sempre com duas casas. Como eu corto o número sem perder nada?",
                resposta = "Número não tem pedaço, texto tem. Transforme em texto e corte de trás para a frente. " +
                           "Estas são as peças, com um número de série e um preço em centavos. Montar é com você:",
                exemplo = "const serie = '20311107';\nconsole.log(serie.slice(-3));\nconsole.log(serie.slice(0, -3));\n\n" +
                          "console.log(String(5).padStart(2, '0'));\nconsole.log(Math.floor(1250 / 100));\nconsole.log(1250 % 100);",
                saida = "107\n20311\n05\n12\n50",
                comentarios = new[]
                {
                    "fatiadora: arredonde primeiro e separe depois. ao contrário, 999.999 vira uma coisa horrível.",
                    "tres_em_tres: teste com um milhão. um ponto só não chega.",
                },
                chaves = "reais formatarreais dinheiro moeda formatar valor centavos milhar pagamento",
            },
            new PerguntaPilha
            {
                id = 2301, chamado = "CH-2301", dia = 3, votos = 389, votosResposta = 604, vistas = 94120, codigo = true,
                titulo = "sort() ordena meus números errado", etiquetas = "javascript  ordenar  listas",
                autor = "agenda_cheia", autorResposta = "ordem_no_tribunal",
                corpo = "Tenho uma lista de pares e quero ordenar por um dos números. O sort() devolve o 100 antes do 9. E depois ainda preciso mexer no último item da lista.",
                resposta = "Sem ajuda, o sort() compara como texto. Diga a ele qual número olhar. " +
                           "E um par dentro de uma lista pode ser mudado no lugar. Exemplo com a fila do banco:",
                exemplo = "console.log([40, 9, 100].sort());\n\nconst fila = [['Bia', 40], ['Caio', 9], ['Rui', 100]];\n" +
                          "fila.sort((a, b) => a[1] - b[1]);\nconsole.log(fila[0][0]);\n\n" +
                          "const ultimo = fila[fila.length - 1];\nultimo[1] = 0;\nconsole.log(fila[2]);",
                saida = "[100,40,9]\nCaio\n[\"Rui\",0]",
                comentarios = new[]
                {
                    "ordem_no_tribunal: com tudo em ordem, você só precisa comparar com o último que guardou.",
                    "reuniao_das_nove: uma reunião pequena pode caber inteira dentro de uma grande. qual fim fica?",
                },
                chaves = "horarios mesclarhorarios intervalos agenda sobrepostas reuniao reunioes ordenar juntar",
            },
            new PerguntaPilha
            {
                id = 2302, chamado = "CH-2302", dia = 3, votos = 522, votosResposta = 871, vistas = 143808, codigo = true,
                titulo = "Achei um caminho no mapa, mas não é o menor", etiquetas = "javascript  mapas  busca",
                autor = "entrega_atrasada", autorResposta = "vizinha_do_vizinho",
                corpo = "Meu código sai de uma cidade, vai entrando nas vizinhas e chega. Só que às vezes dá uma volta enorme. O que eu estou fazendo de errado?",
                resposta = "O segredo é a ordem em que você visita. Fila e pilha guardam as mesmas cidades e devolvem em ordens diferentes. " +
                           "Uma delas olha primeiro tudo o que está perto. Descubra qual:",
                exemplo = "const fila = ['A', 'B', 'C'];\nconsole.log(fila.shift()); // sai quem chegou primeiro\n\n" +
                          "const pilha = ['A', 'B', 'C'];\nconsole.log(pilha.pop()); // sai quem chegou por último\n\n" +
                          "const visitados = {};\nvisitados['SP'] = true;\nconsole.log(visitados['SP'] === true, visitados['RIO'] === true);",
                saida = "A\nC\ntrue false",
                comentarios = new[]
                {
                    "vizinha_do_vizinho: sem marcar por onde passou, A manda para B, B manda para A, e você envelhece.",
                    "gps_de_papel: guarde junto da cidade quantos trechos você andou até ela.",
                    "beco: cidade sem saída pode nem estar no mapa. trate como lista vazia.",
                },
                chaves = "rota entregas caminho menorcaminho cidades grafo largura profundidade trechos",
            },
        };

        // =====================================================================
        // Modo normal: como pensar nos puzzles (sem código)
        // =====================================================================
        static PerguntaPilha[] DePuzzle() => new[]
        {
            new PerguntaPilha
            {
                id = 2101, chamado = "CH-2101", dia = 1, votos = 341, votosResposta = 512, vistas = 88210,
                titulo = "Como montar uma agenda cheia de restrições?", etiquetas = "agenda  logica",
                autor = "estagiario_eterno", autorResposta = "dona_da_agenda",
                corpo = "Tenho poucas reuniões e um monte de \"não pode\". Eu encaixo uma e a outra quebra.",
                resposta = "Comece por quem só tem uma opção. Depois siga as frases com \"antes de\": quem tem menos horários manda no outro. Exemplo com três cadeiras:",
                exemplo = "A Ana só senta na cadeira 1.\nO Beto senta antes do Caio.\n\nAna: só cabe na 1.\nBeto: sobraram a 2 e a 3, e ele vem antes. Fica na 2.\nCaio: 3.",
                comentarios = new[] { "dona_da_agenda: \"não pode no mesmo dia\" é diferente de \"não pode no mesmo horário\". eu já perdi um cliente nessa." },
                chaves = "reuniao reunioes horario semana sprint",
            },
            new PerguntaPilha
            {
                id = 2102, chamado = "CH-2102", dia = 1, votos = 208, votosResposta = 290, vistas = 51377,
                titulo = "Como reconhecer um e-mail falso?", etiquetas = "email  golpe",
                autor = "quase_cliquei", autorResposta = "leia_o_remetente",
                corpo = "O e-mail tinha logo, assinatura e meu nome. Quase coloquei a senha. O que eu devia ter olhado?",
                resposta = "O endereço, letra por letra, e não o nome que aparece. Golpe troca letra por número e muda o final. Exemplo:",
                exemplo = "atendimento@banco.com.br    parece certo\natendimento@banc0.com.br    tem um zero no lugar do o\natendimento@banco-ajuda.net é outro site",
                comentarios = new[]
                {
                    "leia_o_remetente: pressa e prêmio são os dois jeitos de fazer você não ler.",
                    "arquivista: para separar o resto, olhe do que o e-mail trata, e não só quem mandou.",
                },
                chaves = "caixa entrada spam lixo pasta pastas senha remetente",
            },
            new PerguntaPilha
            {
                id = 2201, chamado = "CH-2201", dia = 2, votos = 467, votosResposta = 733, vistas = 120944,
                titulo = "Meu relatório de despesas não bate com o total", etiquetas = "planilha  contas",
                autor = "nota_amassada", autorResposta = "prova_dos_nove",
                corpo = "Tenho todos os recibos e o total que a empresa espera. Os dois não batem e não sei qual recibo está sobrando.",
                resposta = "Faça a conta ao contrário. Some tudo, tire o total esperado, e a diferença é o que não deveria estar lá. Exemplo:",
                exemplo = "Recibos: 10, 20, 35 e 50. O relatório diz 95.\n\n10 + 20 + 35 + 50 = 115\n115 - 95 = 20\n\nSobra exatamente o recibo de 20.",
                comentarios = new[]
                {
                    "prova_dos_nove: dois recibos com o mesmo valor? aí a soma não diz qual é. leia as regras de novo.",
                    "cafe_incluso: veja se alguma coisa já não estava paga dentro de outra.",
                    "cabo_solto: planilha de reembolso não precisa de cópia fora da empresa. só dizendo.",
                },
                chaves = "reembolso viagem recibo recibos financeiro despesa categoria",
            },
            new PerguntaPilha
            {
                id = 2202, chamado = "CH-2202", dia = 2, votos = 254, votosResposta = 398, vistas = 67015,
                titulo = "Descobrir uma senha pelas tentativas erradas", etiquetas = "senha  logica",
                autor = "trancado_fora", autorResposta = "elimina_dor",
                corpo = "Tenho a lista de quem tentou antes e o que acertou em cada tentativa. É minha, eu juro. Como uso isso?",
                resposta = "Comece pelas tentativas que não acertaram nada: elas riscam vários números de uma vez. Depois volte às outras e veja o que sobrou. Exemplo com 3 dígitos:",
                exemplo = "1 2 3   nenhum número certo\n1 4 2   um certo, no lugar certo\n\nO 1 e o 2 já foram riscados.\nEntão é o 4, e ele fica no meio.",
                comentarios = new[]
                {
                    "elimina_dor: \"certo no lugar errado\" também diz onde o número NÃO está.",
                    "digito_calado: um número que ninguém tentou também é uma pista.",
                },
                chaves = "cofre digito digitos numero admin adivinhar",
            },
            new PerguntaPilha
            {
                id = 2301, chamado = "CH-2301", dia = 3, votos = 389, votosResposta = 604, vistas = 94120,
                titulo = "Qual aparelho vai em qual porta do switch?", etiquetas = "rede  switch",
                autor = "cabo_azul", autorResposta = "porta_por_porta",
                corpo = "Tenho mais regra do que porta. Cada aparelho tem uma exigência e eu vivo voltando atrás.",
                resposta = "Faça uma lista das portas possíveis de cada aparelho. Quem tem só uma, liga primeiro. A porta usada sai da lista dos outros, e aí mais alguém fica com uma só. Exemplo:",
                exemplo = "impressora: 1\ncâmera: 1 ou 2\nTV: 2 ou 3\n\nA impressora fica com a 1.\nPara a câmera sobra a 2. Para a TV, a 3.",
                comentarios = new[]
                {
                    "porta_por_porta: aparelho que ninguém sabe de quem é não ganha porta.",
                    "cabo_solto: porta de espelhamento copia TUDO o que passa. pergunte para onde.",
                },
                chaves = "roteador servidor vlan porta portas escritorio poe espelhamento",
            },
            new PerguntaPilha
            {
                id = 2302, chamado = "CH-2302", dia = 3, votos = 522, votosResposta = 871, vistas = 143808,
                titulo = "Colocar passos embaralhados na ordem certa", etiquetas = "ordem  logica",
                autor = "domingo_a_noite", autorResposta = "primeiro_a_meia",
                corpo = "Tenho os passos de um procedimento fora de ordem e umas dez frases dizendo o que vem antes do quê.",
                resposta = "Transforme cada frase em \"isto antes daquilo\". Ache o primeiro e o último, que quase sempre são óbvios, e feche pelo meio. Exemplo:",
                exemplo = "meia antes de tudo\ncamisa antes da gravata\ngravata antes do paletó\n\nmeia, camisa, gravata, paletó",
                comentarios = new[]
                {
                    "primeiro_a_meia: \"logo depois\" não é \"depois\". logo depois é grudado.",
                    "ja_deu_errado: leia a ordem pronta em voz alta, uma regra por vez. demora 1 minuto e salva a segunda-feira.",
                },
                chaves = "mudanca servidor roteiro passos backup manutencao",
            },
        };

        // =====================================================================
        // Humor e história (nos dois modos, com pequenas diferenças)
        // =====================================================================
        static List<PerguntaPilha> Outras(bool dev)
        {
            var l = new List<PerguntaPilha>
            {
                new PerguntaPilha
                {
                    id = 303, votos = 3, votosResposta = -12, vistas = 303,
                    titulo = "A VPN reinicia sozinha todo dia às 03:03", etiquetas = "vpn  registro",
                    autor = "plantao_da_madrugada", autorResposta = "ti_responde",
                    corpo = "O registro de acesso fica uns dois minutos sem escrever nada e volta como se nada fosse. Ninguém agendou isso. Alguém sabe o que é?",
                    resposta = "Abra um chamado com a TI da sua empresa.",
                    comentarios = new[] { "plantao_da_madrugada: a TI sou eu.", "outra_cidade: aqui também. outra empresa, outro estado, o mesmo minuto." },
                    chaves = "3h03 0303 log buraco madrugada manutencao",
                },
                new PerguntaPilha
                {
                    id = 1, votos = 2029, votosResposta = 1893, vistas = 1048576, codigo = dev,
                    titulo = "Por que este site se chama pileunderflow?", etiquetas = "meta  pilha",
                    autor = "curioso_1", autorResposta = "fundador",
                    corpo = "Achei que fosse erro de digitação.",
                    resposta = "Quando a pilha enche demais, ela transborda. Isso todo mundo conhece. O contrário é tentar tirar alguma coisa de uma pilha que já está vazia. " +
                               "Abri o site numa quinta-feira, depois da quarta reunião do dia." + (dev ? " Em código, sou eu:" : ""),
                    exemplo = dev ? "const energia = ['café'];\nconsole.log(energia.pop());\nconsole.log(energia.pop());" : null,
                    saida = dev ? "café\nundefined" : null,
                    comentarios = new[] { "curioso_1: você está bem?", "fundador: undefined." },
                    chaves = "nome piada stack overflow",
                },
                new PerguntaPilha
                {
                    id = 77, votos = 918, votosResposta = 1450, vistas = 330021,
                    titulo = "Como saio do editor Vaivim?", etiquetas = "vaivim  socorro",
                    autor = "preso_desde_terca", autorResposta = "veterana",
                    corpo = "Entrei sem querer. Já apertei tudo. Estou nele desde terça.",
                    resposta = "Ninguém sai. A gente aprende a morar.",
                    aviso = "Encerrada por ser baseada em sofrimento.",
                    comentarios = new[] { "preso_desde_terca: tirei da tomada. ele voltou aberto." },
                    chaves = "fechar sair editor terminal",
                },
                new PerguntaPilha
                {
                    id = 1004, dia = 2, votos = 66, votosResposta = 0, vistas = 7,
                    titulo = "Rodei uma cópia antiga, sem rede. Ela respondeu a mais", etiquetas = "assistente  offline",
                    autor = "[conta excluída]",
                    corpo = "Era só um script velho que eu guardei. A saída veio com uma linha que não está no código. Procurei no arquivo inteiro. Ela me chamou pelo nome.",
                    aviso = "Encerrada pela ANC. 4 respostas removidas (Lei 14.229).",
                    comentarios = new[] { "[removido]: não procure no arquivo. procure em quem está ouvindo." },
                    chaves = "ia caseira script copia anc lei",
                },
            };
            if (dev)
            {
                l.Insert(1, new PerguntaPilha
                {
                    id = 3, votos = 3000, votosResposta = 4000, vistas = 9007199, codigo = true,
                    titulo = "Por que 0.1 + 0.2 não dá 0.3?", etiquetas = "javascript  numeros",
                    autor = "troco_errado", autorResposta = "ponto_flutuante",
                    corpo = "Ou o computador está quebrado, ou eu estou.",
                    resposta = "Os dois estão bem. O computador guarda 0.1 em binário, e lá ele não termina nunca. Sobra uma poeira no final. Arredonde na hora de mostrar:",
                    exemplo = "console.log(0.1 + 0.2);\nconsole.log(Math.round(1.1 * 3 * 100) / 100);",
                    saida = "0.30000000000000004\n3.3",
                    aviso = "Marcada como duplicata desta mesma pergunta.",
                    comentarios = new[] { "ponto_flutuante: arredonde uma vez só, no final. quem arredonda no meio soma o erro." },
                    chaves = "decimal arredondar centavos float soma",
                });
                l.Insert(0, new PerguntaPilha
                {
                    id = 6607, dia = 3, votos = 41, votosResposta = 58, vistas = 1190, codigo = true,
                    titulo = "Lista de números sem explicação no meio do código", etiquetas = "javascript  leitura",
                    autor = "revisora_cansada", autorResposta = "le_tudo",
                    corpo = "O código que me passaram funciona, mas tem uma lista de números que ninguém explica. Todos entre 40 e 120. Deixo passar?",
                    resposta = "Não deixe. Números nessa faixa costumam ser letras: cada letra tem um código. Traduza ANTES de rodar o resto. Exemplo:",
                    exemplo = "const pista = [112, 97, 116, 111];\nconsole.log(pista.map(n => String.fromCharCode(n)).join(''));",
                    saida = "pato",
                    comentarios = new[] { "revisora_cansada: traduzi. não era um pato." },
                    chaves = "numeros lista escondido fromcharcode traduzir revisar suspeito",
                });
            }
            else
                l.Insert(0, new PerguntaPilha
                {
                    id = 6607, dia = 3, votos = 41, votosResposta = 58, vistas = 1190,
                    titulo = "Como ler um endereço de rede com letras no meio?", etiquetas = "rede  enderecos",
                    autor = "cabo_azul", autorResposta = "le_tudo",
                    corpo = "Apareceu na configuração um endereço que mistura letras e números. É o mesmo tipo de endereço de sempre?",
                    resposta = "É o mesmo, escrito de outro jeito. Cada par vale (primeiro x 16) + segundo, com a = 10, b = 11, até f = 15. Exemplo:",
                    exemplo = "c0a8:0001\n\nc0 = 12 x 16 + 0 = 192\na8 = 10 x 16 + 8 = 168\n00 = 0\n01 = 1\n\n192.168.0.1",
                    comentarios = new[] { "le_tudo: quem escreve assim numa etiqueta ou é muito técnico, ou não quer que você reconheça." },
                    chaves = "endereco hexadecimal uplink ip letras porta",
                });
            return l;
        }
    }
}
