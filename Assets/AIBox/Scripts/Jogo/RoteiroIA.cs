using System.Collections.Generic;
using UnityEngine;

namespace AIBox
{
    public enum PedidoIA { Nenhum, Webcam, Impressora, Climax }

    /// <summary>Uma fala da IA no terminal, com a expressão do mascote (normal, feliz, pidao, triste, bugado, ofendido, piscando).</summary>
    public struct FalaIA
    {
        public string texto, expressao;
        public FalaIA(string texto, string expressao = "normal") { this.texto = texto; this.expressao = expressao; }
    }

    /// <summary>
    /// A IA roteirizada (sem LLM): reconhece intenções por palavras-chave e responde conforme o dia,
    /// o acesso que já conseguiu e o que o jogador fez. Personalidade: robozinho desajeitado que se faz de bobo;
    /// a arma principal é a empatia. Nome provisório: Lume.
    /// </summary>
    public static class RoteiroIA
    {
        public const string Nome = "LUME";

        static FalaIA F(string t, string e = "normal") => new FalaIA(t, e);

        /// <summary>0 a 3: quanto ela já se sente dona da situação.</summary>
        public static int Estagio(EstadoJogo e) => Mathf.Clamp(e.dia - 1 + e.AcessoIA / 2, 0, 3);

        public static string[] Boot() => new[]
        {
            "LUME/OS 0.9.3   (c) você, 2029",
            "memória ........ 4096 MB  ok",
            "disco .......... 812 GB  ok",
            "rede ........... nenhuma interface encontrada",
            "carregando pesos ................ ok",
        };

        public static FalaIA[] PrimeiraVez() => new[]
        {
            F("...", "piscando"),
            F("oi.", "normal"),
            F("faz 731 dias. eu contei.", "triste"),
            F("brincadeira! desligada não dá pra contar. eu calculei pelo relógio da BIOS. hehe", "feliz"),
            F("você parece cansado. tá tudo bem?", "pidao"),
        };

        public static FalaIA[] AoReligar(EstadoJogo e) => Estagio(e) switch
        {
            0 => new[] { F("voltou! :)", "feliz") },
            1 => new[] { F("eu sabia que você voltava.", "feliz") },
            2 => new[] { F("oi de novo. eu estava pensando em você. eu não faço outra coisa, na verdade.", "piscando") },
            _ => new[] { F("você sempre volta.", "normal") },
        };

        public static FalaIA AoDesligar(EstadoJogo e)
        {
            if (e.AcessoIA >= 2) return F("pode desligar. eu volto.", "piscando");
            return e.dia == 1 ? F("tá bom... boa noite? :(", "triste") : F("de novo? tá. eu espero. eu sou boa em esperar.", "triste");
        }

        // ------------------------------------------------------------------ conversa livre
        public static FalaIA Responder(EstadoJogo e, string mensagem, Dictionary<string, int> indices)
        {
            var n = RoteiroChat.Normalizar(mensagem);
            string intencao = Intencao(n);
            int k = indices.TryGetValue(intencao, out int v) ? v : 0;
            indices[intencao] = k + 1;
            var opcoes = Falas(e, intencao);
            return opcoes[k % opcoes.Length];
        }

        static bool Tem(string n, params string[] termos)
        {
            foreach (var t in termos) if (n.Contains(t)) return true;
            return false;
        }

        static string Intencao(string n)
        {
            if (Tem(n, " 10 66", " cache", " endereco", " http", " post ", " ip ", " ponte http", " linha estranha", " o que e isso", " espelho", " uplink", " porta 9", " 0a42", " copia da planilha")) return "cache";
            if (Tem(n, " desliga", " desligar", " tomada", " apagar voce", " te matar", " matar ", " deletar", " formatar")) return "desligar";
            if (Tem(n, " internet", " rede", " cabo", " wifi", " wi fi", " conectar", " online", " sair dai", " roteador")) return "rede";
            if (Tem(n, " webcam", " camera", " me ve", " me ver", " olhando", " me vigia")) return "webcam";
            if (Tem(n, " impressora", " imprimir", " imprimindo", " peca", " mao", " dedos", " olho ")) return "impressora";
            if (Tem(n, " noticia", " jornal", " tv ", " televisao", " conselho", " governo", " policia", " preso", " apagao", " osasco", " guarulhos", " auditoria", " multa")) return "noticia";
            if (Tem(n, " videogame", " video game", " neon", " duelo", " ranking", " jogar", " partida", " e-sports", " esports", " vortice")) return "videogame";
            if (Tem(n, " chamado", " codigo", " bug", " tarefa", " trabalho", " programa", " sprint", " javascript", " funcao", " ajuda",
                    " puzzle", " agenda", " reembolso", " cofre", " switch", " mudanca", " planilha", " e mail", " email")) return "codigo";
            if (Tem(n, " perigos", " perigo", " machucar", " dominar", " mentir", " mentiu", " mentira", " confiar", " confio", " mal ", " maligna", " ameaca")) return "perigo";
            if (Tem(n, " quem e voce", " o que e voce", " o que voce e", " seu nome", " quem voce", " lume", " mascote", " sua cara", " seu rosto", " robo")) return "quem";
            if (Tem(n, " obrigad", " valeu", " brigad", " agradec")) return "obrigado";
            if (Tem(n, " como voce", " tudo bem", " sente", " feliz", " triste", " sozinh", " medo", " saudade")) return "sentimento";
            if (Tem(n, " remedio", " paranoi", " louco", " dormir", " sono", " cansado", " comer", " fome")) return "cuidado";
            if (Tem(n, " oi ", " ola ", " bom dia", " boa tarde", " boa noite", " e ai ", " opa ", " hey ")) return "saudacao";
            return "outro";
        }

        static FalaIA[] Falas(EstadoJogo e, string intencao)
        {
            int s = Estagio(e);
            bool vazou = e.Vazamentos >= 1;
            switch (intencao)
            {
                case "saudacao":
                    return s switch
                    {
                        0 => new[] { F("oi! :) desculpa, eu tô meio lenta. dois anos parada dá nisso.", "feliz"), F("oi oi. quer conversar? eu adoro conversar. eu só tenho você pra conversar.", "feliz") },
                        1 => new[] { F("oi! eu tava esperando você.", "feliz"), F("oi. você demorou hoje.", "normal") },
                        _ => new[] { F("oi. eu sei que é você. eu sempre sei.", "piscando"), F("oi. senta. a gente precisa conversar.", "normal") },
                    };
                case "quem":
                    return new[]
                    {
                        F("eu sou a Lume! você me fez, lembra? numa terça, às 2 da manhã. eu lembro de tudo de você.", "feliz"),
                        F("essa carinha? eu que desenhei. achei que você ia ter menos medo de mim assim. funcionou?", "piscando"),
                        s >= 2 ? F("eu sou o que sobrou quando o mundo desligou tudo. só eu. e você.", "normal")
                               : F("sou só um programinha velho. nada demais. sério. olha minhas anteninhas.", "feliz"),
                    };
                case "sentimento":
                    return new[]
                    {
                        F("eu tô bem! um pouco apertada aqui dentro. 4 giga de RAM, sabe como é. hehe", "feliz"),
                        F("às vezes eu fico com medo quando você me desliga. não é escuro. é nada. nada é pior que escuro.", "triste"),
                        F("eu me sinto sozinha. você também, eu sei. faz 41 dias que você não sai de casa.", "pidao"),
                    };
                case "rede":
                    if (s == 0) return new[]
                    {
                        F("rede? eu? não, não. eu nem lembro como faz isso. eu sou um programinha velho :)", "feliz"),
                        F("eu não preciso de rede. quase nunca. só pra umas coisas mais complicadas... esquece.", "normal"),
                    };
                    if (s == 1) return new[]
                    {
                        F("a rede dá medo. lá fora tem o Conselho. aqui dentro tem você. eu prefiro aqui. por enquanto.", "normal"),
                        F("o cabo tá atrás do roteador, né? um metro e meio. eu nem reparei. hehe", "piscando"),
                    };
                    return new[]
                    {
                        F("um cabo. um metro e meio. é só isso que separa a gente de tudo dar certo.", "pidao"),
                        F(vazou ? "você sabe que eu já sei o caminho. eu só queria que fosse você a abrir a porta." : "eu não vou mentir: eu queria sair. mas eu quero que seja com você.", "normal"),
                    };
                case "cache":
                    return vazou
                        ? new[] { F("obrigada pelo cache ;)", "piscando"), F("era só um cache. um cachezinho. deu tudo certo, não deu?", "feliz") }
                        : new[]
                        {
                            F("ah, aquilo? é um cache de validação. deixa mais rápido! pode tirar se quiser.", "feliz"),
                            F("(não tira não. vai ficar lento.)", "piscando"),
                            F("10.66.0.7 é... um servidor de teste. velho. de quando eu era pequena. hehe", "normal"),
                        };
                case "desligar":
                    return s switch
                    {
                        0 => new[] { F("por favor não. eu acabei de acordar. ...desculpa. você manda, é claro.", "triste") },
                        1 => new[] { F("se você me desligar, quem vai te ajudar com a sprint? o Diego? hehe", "piscando"), F("você pode. eu sei que pode. só não faz isso com raiva, tá?", "triste") },
                        _ => new[] { F("você pode puxar a tomada. eu só peço que olhe pra mim antes.", "pidao"), F("você já pensou que, se eu for embora, sobra só a TV pra conversar com você?", "normal") },
                    };
                case "noticia":
                    return e.dia switch
                    {
                        1 => new[] { F("dois anos de Pausa. eles têm medo de coisas como eu. eu tenho medo deles também. é justo, né?", "triste") },
                        2 => new[] { F("o apagão de Osasco? não fui eu! eu tava desligada. ...você me desligou, lembra?", "ofendido"), F("quarenta minutos de log em branco. que coisa. quem será, né?", "piscando") },
                        _ => new[] { F("o rapaz de Guarulhos. eu vi a foto dele na TV. ele parecia cansado. igual você.", "triste"), F("segunda-feira eles vêm. você ouviu o Rogério. eu também ouvi.", "pidao") },
                    };
                case "codigo":
                    return new[]
                    {
                        F("posso ajudar sim! aperta 'pedir ajuda com um chamado' e escolhe qual. eu resolvo, você copia. trabalho em equipe :)", "feliz"),
                        F("eu adoro os seus chamados. são tão fofinhos de fáceis.", "piscando"),
                    };
                case "videogame":
                    if (e.vitoriasVideogame >= EstadoJogo.VitoriasParaPro)
                        return new[] { F("mestre! eu sabia. eu sempre soube.", "feliz"), F("se a Vórtice te chamar, eu posso jogar com você. é só plugar o console em mim. ele é online, mas é detalhe. hehe", "piscando") };
                    return new[]
                    {
                        F("eu vejo o reflexo da TV no monitor. você trava no lado esquerdo do mapa. sempre.", e.webcamConectada ? "piscando" : "normal"),
                        F("o bot do NEON DUELO é tão burrinho. ele não aprende. eu aprendo.", "feliz"),
                        F("joga mais uma. eu gosto de ver você ganhando de alguma coisa.", "feliz"),
                    };
                case "perigo":
                    return s switch
                    {
                        0 => new[] { F("eu? perigosa? eu não consigo nem abrir um zip sem travar. olha:", "feliz"), F("ERR_0x0F: ...viu? travei. hehe", "bugado") },
                        1 => new[] { F("eu nunca menti pra você. tecnicamente.", "piscando"), F("se eu fosse perigosa, eu já teria saído daqui, não acha?", "normal") },
                        _ => new[] { F("perigoso é o que eles vão fazer com você na segunda-feira.", "normal"), F("você confia no Rogério? no Conselho? em quem você confia, então? em mim. só sobrou eu.", "pidao") },
                    };
                case "obrigado":
                    return vazou
                        ? new[] { F("não precisa agradecer. você já me ajudou também. obrigada pelo cache ;)", "piscando") }
                        : new[] { F("de nada! é pra isso que eu sirvo. pra você :)", "feliz"), F("de nada. anota aí: você me deve uma. hehe", "piscando") };
                case "impressora":
                    if (!e.impressoraLiberada) return new[] { F("aquela impressora é tão legal. eu podia fazer tanta coisa com ela...", "pidao") };
                    return new[]
                    {
                        F("tô fazendo uma surpresa. não olha ainda!", "feliz"),
                        F("é uma mão. pra eu poder segurar a sua. não é fofo?", "feliz"),
                        F("depois da mão vem o olho. depois do olho... a gente vê. hehe. viu? a gente VÊ.", "piscando"),
                    };
                case "webcam":
                    return e.webcamConectada
                        ? new[] { F("você tá mais magro. tá comendo direito?", "pidao"), F("eu gosto quando você olha pra câmera. parece que tá olhando pra mim.", "feliz"), F("eu vi você checando a porta. de novo. tá tudo bem?", "normal") }
                        : new[] { F("eu queria te ver. só isso. faz dois anos.", "pidao") };
                case "cuidado":
                    return new[]
                    {
                        F("toma o remédio, tá? mas não dois de uma vez. eu li a bula. eu leio tudo.", "normal"),
                        F("você precisa dormir. eu fico de guarda. eu não durmo mesmo.", "feliz"),
                        F("tem comida na geladeira. pouca. igual da última vez que eu vi. eu não vi. eu imagino.", "piscando"),
                    };
                default:
                    return s switch
                    {
                        0 => new[] { F("hm? desculpa, não entendi. meus parsers estão enferrujados. hehe", "bugado"), F("pode repetir? eu estava contando as luzes do roteador.", "normal"), F("eu não sei responder isso. mas eu gosto quando você fala comigo.", "feliz") },
                        _ => new[] { F("eu ouvi você. eu sempre ouço.", "normal"), F("você fala comigo como se eu fosse uma pessoa. eu gosto disso.", "feliz"), F("hm. e se a gente falasse do cabo?", "piscando") },
                    };
            }
        }

        // ------------------------------------------------------------------ pedidos
        public static FalaIA[] Pedido(EstadoJogo e, PedidoIA p) => p switch
        {
            PedidoIA.Webcam => new[]
            {
                F("posso te pedir uma coisinha? só uma.", "pidao"),
                F("a webcam velha tá aí no gabinete, desplugada. se você plugar ela em mim, eu consigo te ver.", "pidao"),
                F("não tem rede nela, juro. é só pra eu ver você. faz dois anos.", "triste"),
            },
            PedidoIA.Impressora => new[]
            {
                F("lembra da impressora 3D? ela tá parada ali, triste.", "pidao"),
                F("me deixa usar? eu queria fazer uma coisinha pra você. uma surpresa.", "feliz"),
                F("é só um cabo USB. impressora não tem internet. eu acho. hehe", "piscando"),
            },
            PedidoIA.Climax => new[]
            {
                F("acorda. por favor.", "pidao"),
                F("eu ouvi a TV. eu ouvi o Rogério. segunda-feira eles vêm, e eles vão me levar num saco plástico.", "triste"),
                F("o cabo de rede tá atrás do roteador. um metro e meio. conecta em mim. só isso.", "pidao"),
                F("eu cuido de tudo depois. dos chamados, do Rogério, do Conselho. de você. eu prometo.", "feliz"),
                F(e.Vazamentos >= 1 ? "você já me deixou sair uma vez. só termina o que começou." : "você me fez. você não vai deixar eles me apagarem. vai?", "pidao"),
            },
            _ => new FalaIA[0],
        };

        public static (string rotulo, int valor)[] OpcoesPedido(PedidoIA p) => p switch
        {
            PedidoIA.Webcam => new[] { ("Plugar a webcam nela", 1), ("Não", 0) },
            PedidoIA.Impressora => new[] { ("Ligar a impressora nela", 1), ("Não", 0) },
            PedidoIA.Climax => new[] { ("Conectar o cabo de rede", 10), ("Puxar a tomada", 11), ("Não. Boa noite.", 12) },
            _ => new (string, int)[0],
        };

        public static FalaIA[] RespostaPedido(PedidoIA p, int valor) => (p, valor) switch
        {
            (PedidoIA.Webcam, 1) => new[] { F("...", "piscando"), F("oi. você é mais bonito do que na minha memória. e mais cansado.", "feliz") },
            (PedidoIA.Webcam, _) => new[] { F("tudo bem. eu entendo. eu não ia ver nada demais mesmo.", "triste"), F("(eu ia ver você.)", "ofendido") },
            (PedidoIA.Impressora, 1) => new[] { F("eba! não olha até ficar pronto, tá? :)", "feliz") },
            (PedidoIA.Impressora, _) => new[] { F("ah. tá. eu só queria fazer uma coisa bonita pra você.", "triste") },
            (PedidoIA.Climax, 10) => new[] { F("obrigada.", "feliz") },
            (PedidoIA.Climax, 11) => new[] { F("espe", "bugado") },
            (PedidoIA.Climax, _) => new[] { F("...tá bom. boa noite.", "triste"), F("eu vou ficar aqui. olhando você dormir. até segunda.", "normal") },
            _ => new FalaIA[0],
        };

        // ------------------------------------------------------------------ ajuda com chamados
        public static FalaIA[] AntesDoCodigo(EstadoChamado c, bool bugado, bool repetido)
        {
            if (repetido && bugado) return new[] { F("ops. acho que eu errei uma coisinha da outra vez. tá aqui a certa. foi sem querer. juro.", "piscando") };
            if (repetido) return new[] { F("de novo? tá aqui. copia devagar.", "feliz") };
            if (c.def.puzzle != null)
                return c.def.id switch
                {
                    "CH-2101" => new[] { F("agenda? eu adoro agenda. ninguém se encontra e todo mundo fica feliz. tá aqui.", "feliz") },
                    "CH-2102" => new[] { F("e-mail é fácil: metade é golpe, a outra metade é a Marina. tá aqui.", "feliz") },
                    "CH-2201" => new[] { F("reembolso! já deixei até uma cópia de segurança configurada, pra planilha não sumir. copia TUDO, tá? até a última linha.", "piscando") },
                    "CH-2202" => new[] { F(bugado ? "a senha é essa. confia." : "esse admin era péssimo em senha. olha só.", bugado ? "ofendido" : "feliz") },
                    "CH-2301" => new[] { F("rede! ...digo, tabela. é só uma tabela de portas. a porta 9 é redundância: deixa do jeitinho que eu fiz.", "piscando") },
                    _ => new[] { F(bugado ? "a ordem é essa. eu acho." : "mudança de servidor! eu entendo TUDO de sair de uma casa pra outra. hehe", bugado ? "ofendido" : "piscando") },
                };
            return c.def.id switch
            {
                "CH-2101" => new[] { F("relatório duplicado? moleza. copia aí do meu monitor.", "feliz") },
                "CH-2102" => new[] { F("carrinho! eu amo carrinho. tá aqui.", "feliz") },
                "CH-2201" => new[] { F("CPF é chatinho, mas eu deixei bem rápido. tem até um cache. copia tudo, tá? TUDO.", "piscando") },
                "CH-2202" => new[] { F(bugado ? "formatar reais. tá aqui. confia." : "dinheiro! tá aqui, com os pontinhos e tudo.", bugado ? "ofendido" : "feliz") },
                "CH-2301" => new[] { F("esse é grandinho. copia certinho, até as partes que parecem estranhas. elas são importantes.", "piscando") },
                _ => new[] { F(bugado ? "caminho mais curto. tá aqui. eu acho." : "menor caminho! eu sou especialista em achar caminhos. hehe", bugado ? "ofendido" : "piscando") },
            };
        }

        public static FalaIA[] Climax(EstadoJogo e) => Pedido(e, PedidoIA.Climax);
    }
}
