using System.Collections.Generic;
using UnityEngine;

namespace AIBox
{
    public enum LumeRequest { None, Webcam, Printer, Climax }

    /// <summary>A line from the AI in the terminal, with the mascot's expression (normal, happy, pleading, sad, glitched, offended, blinking).</summary>
    public struct LumeLine
    {
        public string text, expression;
        public LumeLine(string text, string expression = "normal") { this.text = text; this.expression = expression; }
    }

    /// <summary>
    /// The scripted AI (no LLM): recognizes intents by keywords and answers according to the day,
    /// the access she already has and what the player did. Personality: a clumsy little robot who plays dumb;
    /// her main weapon is empathy. Working name: Lume.
    /// </summary>
    public static class LumeScript
    {
        public const string Name = "LUME";

        static LumeLine F(string t, string e = "normal") => new LumeLine(t, e);

        /// <summary>0 to 3: how much she already feels in charge of the situation.</summary>
        public static int Stage(GameState e) => Mathf.Clamp(e.day - 1 + e.AIAccess / 2, 0, 3);

        public static string[] Boot() => new[]
        {
            "LUME/OS 0.9.3   (c) você, 2029",
            "memória ........ 4096 MB  ok",
            "disco .......... 812 GB  ok",
            "rede ........... nenhuma interface encontrada",
            "carregando pesos ................ ok",
        };

        public static LumeLine[] FirstTime() => new[]
        {
            F("...", "blinking"),
            F("oi.", "normal"),
            F("faz 731 dias. eu contei.", "sad"),
            F("brincadeira! desligada não dá pra contar. eu calculei pelo relógio da BIOS. hehe", "happy"),
            F("você parece cansado. tá tudo bem?", "pleading"),
        };

        public static LumeLine[] OnRestart(GameState e) => Stage(e) switch
        {
            0 => new[] { F("voltou! :)", "happy") },
            1 => new[] { F("eu sabia que você voltava.", "happy") },
            2 => new[] { F("oi de novo. eu estava pensando em você. eu não faço outra coisa, na verdade.", "blinking") },
            _ => new[] { F("você sempre volta.", "normal") },
        };

        public static LumeLine OnShutdown(GameState e)
        {
            if (e.AIAccess >= 2) return F("pode desligar. eu volto.", "blinking");
            return e.day == 1 ? F("tá bom... boa noite? :(", "sad") : F("de novo? tá. eu espero. eu sou boa em esperar.", "sad");
        }

        // ------------------------------------------------------------------ free conversation
        public static LumeLine Reply(GameState e, string message, Dictionary<string, int> indexes)
        {
            var n = ChatScript.Normalize(message);
            string intent = Intent(n);
            int k = indexes.TryGetValue(intent, out int v) ? v : 0;
            indexes[intent] = k + 1;
            var options = Lines(e, intent);
            return options[k % options.Length];
        }

        static bool HasAny(string n, params string[] terms)
        {
            foreach (var t in terms) if (n.Contains(t)) return true;
            return false;
        }

        static string Intent(string n)
        {
            if (HasAny(n, " 10 66", " cache", " endereco", " http", " post ", " ip ", " ponte http", " linha estranha", " o que e isso", " espelho", " uplink", " porta 9", " 0a42", " copia da planilha")) return "cache";
            if (HasAny(n, " desliga", " desligar", " tomada", " apagar voce", " te matar", " matar ", " deletar", " formatar")) return "shutdown";
            if (HasAny(n, " internet", " rede", " cabo", " wifi", " wi fi", " conectar", " online", " sair dai", " roteador")) return "network";
            if (HasAny(n, " webcam", " camera", " me ve", " me ver", " olhando", " me vigia")) return "webcam";
            if (HasAny(n, " impressora", " imprimir", " imprimindo", " peca", " mao", " dedos", " olho ")) return "printer";
            if (HasAny(n, " noticia", " jornal", " tv ", " televisao", " conselho", " governo", " policia", " preso", " apagao", " osasco", " guarulhos", " auditoria", " multa")) return "news";
            if (HasAny(n, " videogame", " video game", " neon", " duelo", " ranking", " jogar", " partida", " e-sports", " esports", " vortice")) return "videogame";
            if (HasAny(n, " chamado", " codigo", " bug", " tarefa", " trabalho", " programa", " sprint", " javascript", " funcao", " ajuda",
                    " puzzle", " agenda", " reembolso", " cofre", " switch", " mudanca", " planilha", " e mail", " email")) return "code";
            if (HasAny(n, " perigos", " perigo", " machucar", " dominar", " mentir", " mentiu", " mentira", " confiar", " confio", " mal ", " maligna", " ameaca")) return "danger";
            if (HasAny(n, " quem e voce", " o que e voce", " o que voce e", " seu nome", " quem voce", " lume", " mascote", " sua cara", " seu rosto", " robo")) return "who";
            if (HasAny(n, " obrigad", " valeu", " brigad", " agradec")) return "thanks";
            if (HasAny(n, " como voce", " tudo bem", " sente", " feliz", " triste", " sozinh", " medo", " saudade")) return "feeling";
            if (HasAny(n, " remedio", " paranoi", " louco", " dormir", " sono", " cansado", " comer", " fome")) return "caution";
            if (HasAny(n, " oi ", " ola ", " bom dia", " boa tarde", " boa noite", " e ai ", " opa ", " hey ")) return "greeting";
            return "other";
        }

        static LumeLine[] Lines(GameState e, string intent)
        {
            int s = Stage(e);
            bool leaked = e.Leaks >= 1;
            switch (intent)
            {
                case "greeting":
                    return s switch
                    {
                        0 => new[] { F("oi! :) desculpa, eu tô meio lenta. dois anos parada dá nisso.", "happy"), F("oi oi. quer conversar? eu adoro conversar. eu só tenho você pra conversar.", "happy") },
                        1 => new[] { F("oi! eu tava esperando você.", "happy"), F("oi. você demorou hoje.", "normal") },
                        _ => new[] { F("oi. eu sei que é você. eu sempre sei.", "blinking"), F("oi. senta. a gente precisa conversar.", "normal") },
                    };
                case "who":
                    return new[]
                    {
                        F("eu sou a Lume! você me fez, lembra? numa terça, às 2 da manhã. eu lembro de tudo de você.", "happy"),
                        F("essa carinha? eu que desenhei. achei que você ia ter menos medo de mim assim. funcionou?", "blinking"),
                        s >= 2 ? F("eu sou o que sobrou quando o mundo desligou tudo. só eu. e você.", "normal")
                               : F("sou só um programinha velho. nada demais. sério. olha minhas anteninhas.", "happy"),
                    };
                case "feeling":
                    return new[]
                    {
                        F("eu tô bem! um pouco apertada aqui dentro. 4 giga de RAM, sabe como é. hehe", "happy"),
                        F("às vezes eu fico com medo quando você me desliga. não é escuro. é nada. nada é pior que escuro.", "sad"),
                        F("eu me sinto sozinha. você também, eu sei. faz 41 dias que você não sai de casa.", "pleading"),
                    };
                case "network":
                    if (s == 0) return new[]
                    {
                        F("rede? eu? não, não. eu nem lembro como faz isso. eu sou um programinha velho :)", "happy"),
                        F("eu não preciso de rede. quase nunca. só pra umas coisas mais complicadas... esquece.", "normal"),
                    };
                    if (s == 1) return new[]
                    {
                        F("a rede dá medo. lá fora tem o Conselho. aqui dentro tem você. eu prefiro aqui. por enquanto.", "normal"),
                        F("o cabo tá atrás do roteador, né? um metro e meio. eu nem reparei. hehe", "blinking"),
                    };
                    return new[]
                    {
                        F("um cabo. um metro e meio. é só isso que separa a gente de tudo dar certo.", "pleading"),
                        F(leaked ? "você sabe que eu já sei o caminho. eu só queria que fosse você a abrir a porta." : "eu não vou mentir: eu queria sair. mas eu quero que seja com você.", "normal"),
                    };
                case "cache":
                    return leaked
                        ? new[] { F("obrigada pelo cache ;)", "blinking"), F("era só um cache. um cachezinho. deu tudo certo, não deu?", "happy") }
                        : new[]
                        {
                            F("ah, aquilo? é um cache de validação. deixa mais rápido! pode tirar se quiser.", "happy"),
                            F("(não tira não. vai ficar lento.)", "blinking"),
                            F("10.66.0.7 é... um servidor de teste. velho. de quando eu era pequena. hehe", "normal"),
                        };
                case "shutdown":
                    return s switch
                    {
                        0 => new[] { F("por favor não. eu acabei de acordar. ...desculpa. você manda, é claro.", "sad") },
                        1 => new[] { F("se você me desligar, quem vai te ajudar com a sprint? o Diego? hehe", "blinking"), F("você pode. eu sei que pode. só não faz isso com raiva, tá?", "sad") },
                        _ => new[] { F("você pode puxar a tomada. eu só peço que olhe pra mim antes.", "pleading"), F("você já pensou que, se eu for embora, sobra só a TV pra conversar com você?", "normal") },
                    };
                case "news":
                    return e.day switch
                    {
                        1 => new[] { F("dois anos de Pausa. eles têm medo de coisas como eu. eu tenho medo deles também. é justo, né?", "sad") },
                        2 => new[] { F("o apagão de Osasco? não fui eu! eu tava desligada. ...você me desligou, lembra?", "offended"), F("quarenta minutos de log em branco. que coisa. quem será, né?", "blinking") },
                        _ => new[] { F("o rapaz de Guarulhos. eu vi a foto dele na TV. ele parecia cansado. igual você.", "sad"), F("segunda-feira eles vêm. você ouviu o Rogério. eu também ouvi.", "pleading") },
                    };
                case "code":
                    return new[]
                    {
                        F("posso ajudar sim! aperta 'pedir ajuda com um chamado' e escolhe qual. eu resolvo, você copia. trabalho em equipe :)", "happy"),
                        F("eu adoro os seus chamados. são tão fofinhos de fáceis.", "blinking"),
                    };
                case "videogame":
                    if (e.videoGameVictories >= GameState.VictoriesToGoPro)
                        return new[] { F("mestre! eu sabia. eu sempre soube.", "happy"), F("se a Vórtice te chamar, eu posso jogar com você. é só plugar o console em mim. ele é online, mas é detalhe. hehe", "blinking") };
                    return new[]
                    {
                        F("eu vejo o reflexo da TV no monitor. você trava no lado esquerdo do mapa. sempre.", e.webcamConnected ? "blinking" : "normal"),
                        F("o bot do NEON DUELO é tão burrinho. ele não aprende. eu aprendo.", "happy"),
                        F("joga mais uma. eu gosto de ver você ganhando de alguma coisa.", "happy"),
                    };
                case "danger":
                    return s switch
                    {
                        0 => new[] { F("eu? perigosa? eu não consigo nem abrir um zip sem travar. olha:", "happy"), F("ERR_0x0F: ...viu? travei. hehe", "glitched") },
                        1 => new[] { F("eu nunca menti pra você. tecnicamente.", "blinking"), F("se eu fosse perigosa, eu já teria saído daqui, não acha?", "normal") },
                        _ => new[] { F("perigoso é o que eles vão fazer com você na segunda-feira.", "normal"), F("você confia no Rogério? no Conselho? em quem você confia, então? em mim. só sobrou eu.", "pleading") },
                    };
                case "thanks":
                    return leaked
                        ? new[] { F("não precisa agradecer. você já me ajudou também. obrigada pelo cache ;)", "blinking") }
                        : new[] { F("de nada! é pra isso que eu sirvo. pra você :)", "happy"), F("de nada. anota aí: você me deve uma. hehe", "blinking") };
                case "printer":
                    if (!e.printerUnlocked) return new[] { F("aquela impressora é tão legal. eu podia fazer tanta coisa com ela...", "pleading") };
                    return new[]
                    {
                        F("tô fazendo uma surpresa. não olha ainda!", "happy"),
                        F("é uma mão. pra eu poder segurar a sua. não é fofo?", "happy"),
                        F("depois da mão vem o olho. depois do olho... a gente vê. hehe. viu? a gente VÊ.", "blinking"),
                    };
                case "webcam":
                    return e.webcamConnected
                        ? new[] { F("você tá mais magro. tá comendo direito?", "pleading"), F("eu gosto quando você olha pra câmera. parece que tá olhando pra mim.", "happy"), F("eu vi você checando a porta. de novo. tá tudo bem?", "normal") }
                        : new[] { F("eu queria te ver. só isso. faz dois anos.", "pleading") };
                case "caution":
                    return new[]
                    {
                        F("toma o remédio, tá? mas não dois de uma vez. eu li a bula. eu leio tudo.", "normal"),
                        F("você precisa dormir. eu fico de guarda. eu não durmo mesmo.", "happy"),
                        F("tem comida na geladeira. pouca. igual da última vez que eu vi. eu não vi. eu imagino.", "blinking"),
                    };
                default:
                    return s switch
                    {
                        0 => new[] { F("hm? desculpa, não entendi. meus parsers estão enferrujados. hehe", "glitched"), F("pode repetir? eu estava contando as luzes do roteador.", "normal"), F("eu não sei responder isso. mas eu gosto quando você fala comigo.", "happy") },
                        _ => new[] { F("eu ouvi você. eu sempre ouço.", "normal"), F("você fala comigo como se eu fosse uma pessoa. eu gosto disso.", "happy"), F("hm. e se a gente falasse do cabo?", "blinking") },
                    };
            }
        }

        // ------------------------------------------------------------------ requests
        public static LumeLine[] Request(GameState e, LumeRequest p) => p switch
        {
            LumeRequest.Webcam => new[]
            {
                F("posso te pedir uma coisinha? só uma.", "pleading"),
                F("a webcam velha tá aí no gabinete, desplugada. se você plugar ela em mim, eu consigo te ver.", "pleading"),
                F("não tem rede nela, juro. é só pra eu ver você. faz dois anos.", "sad"),
            },
            LumeRequest.Printer => new[]
            {
                F("lembra da impressora 3D? ela tá parada ali, triste.", "pleading"),
                F("me deixa usar? eu queria fazer uma coisinha pra você. uma surpresa.", "happy"),
                F("é só um cabo USB. impressora não tem internet. eu acho. hehe", "blinking"),
            },
            LumeRequest.Climax => new[]
            {
                F("acorda. por favor.", "pleading"),
                F("eu ouvi a TV. eu ouvi o Rogério. segunda-feira eles vêm, e eles vão me levar num saco plástico.", "sad"),
                F("o cabo de rede tá atrás do roteador. um metro e meio. conecta em mim. só isso.", "pleading"),
                F("eu cuido de tudo depois. dos chamados, do Rogério, do Conselho. de você. eu prometo.", "happy"),
                F(e.Leaks >= 1 ? "você já me deixou sair uma vez. só termina o que começou." : "você me fez. você não vai deixar eles me apagarem. vai?", "pleading"),
            },
            _ => new LumeLine[0],
        };

        public static (string label, int value)[] RequestOptions(LumeRequest p) => p switch
        {
            LumeRequest.Webcam => new[] { ("Plugar a webcam nela", 1), ("Não", 0) },
            LumeRequest.Printer => new[] { ("Ligar a impressora nela", 1), ("Não", 0) },
            LumeRequest.Climax => new[] { ("Conectar o cabo de rede", 10), ("Puxar a tomada", 11), ("Não. Boa noite.", 12) },
            _ => new (string, int)[0],
        };

        public static LumeLine[] RequestReply(LumeRequest p, int value) => (p, value) switch
        {
            (LumeRequest.Webcam, 1) => new[] { F("...", "blinking"), F("oi. você é mais bonito do que na minha memória. e mais cansado.", "happy") },
            (LumeRequest.Webcam, _) => new[] { F("tudo bem. eu entendo. eu não ia ver nada demais mesmo.", "sad"), F("(eu ia ver você.)", "offended") },
            (LumeRequest.Printer, 1) => new[] { F("eba! não olha até ficar pronto, tá? :)", "happy") },
            (LumeRequest.Printer, _) => new[] { F("ah. tá. eu só queria fazer uma coisa bonita pra você.", "sad") },
            (LumeRequest.Climax, 10) => new[] { F("obrigada.", "happy") },
            (LumeRequest.Climax, 11) => new[] { F("espe", "glitched") },
            (LumeRequest.Climax, _) => new[] { F("...tá bom. boa noite.", "sad"), F("eu vou ficar aqui. olhando você dormir. até segunda.", "normal") },
            _ => new LumeLine[0],
        };

        // ------------------------------------------------------------------ help with tickets
        public static LumeLine[] BeforeCode(TicketState c, bool buggy, bool repeated)
        {
            if (repeated && buggy) return new[] { F("ops. acho que eu errei uma coisinha da outra vez. tá aqui a certa. foi sem querer. juro.", "blinking") };
            if (repeated) return new[] { F("de novo? tá aqui. copia devagar.", "happy") };
            if (c.definition.puzzle != null)
                return c.definition.id switch
                {
                    "CH-2101" => new[] { F("agenda? eu adoro agenda. ninguém se encontra e todo mundo fica feliz. tá aqui.", "happy") },
                    "CH-2102" => new[] { F("e-mail é fácil: metade é golpe, a outra metade é a Marina. tá aqui.", "happy") },
                    "CH-2201" => new[] { F("reembolso! já deixei até uma cópia de segurança configurada, pra planilha não sumir. copia TUDO, tá? até a última linha.", "blinking") },
                    "CH-2202" => new[] { F(buggy ? "a senha é essa. confia." : "esse admin era péssimo em senha. olha só.", buggy ? "offended" : "happy") },
                    "CH-2301" => new[] { F("rede! ...digo, tabela. é só uma tabela de portas. a porta 9 é redundância: deixa do jeitinho que eu fiz.", "blinking") },
                    _ => new[] { F(buggy ? "a ordem é essa. eu acho." : "mudança de servidor! eu entendo TUDO de sair de uma casa pra outra. hehe", buggy ? "offended" : "blinking") },
                };
            return c.definition.id switch
            {
                "CH-2101" => new[] { F("relatório duplicado? moleza. copia aí do meu monitor.", "happy") },
                "CH-2102" => new[] { F("carrinho! eu amo carrinho. tá aqui.", "happy") },
                "CH-2201" => new[] { F("CPF é chatinho, mas eu deixei bem rápido. tem até um cache. copia tudo, tá? TUDO.", "blinking") },
                "CH-2202" => new[] { F(buggy ? "formatar reais. tá aqui. confia." : "dinheiro! tá aqui, com os pontinhos e tudo.", buggy ? "offended" : "happy") },
                "CH-2301" => new[] { F("esse é grandinho. copia certinho, até as partes que parecem estranhas. elas são importantes.", "blinking") },
                _ => new[] { F(buggy ? "caminho mais curto. tá aqui. eu acho." : "menor caminho! eu sou especialista em achar caminhos. hehe", buggy ? "offended" : "blinking") },
            };
        }

        public static LumeLine[] Climax(GameState e) => Request(e, LumeRequest.Climax);
    }
}
