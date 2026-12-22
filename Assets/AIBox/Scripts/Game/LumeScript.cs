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
            Loc.T("Lume/boot.1"),
            Loc.T("Lume/boot.2"),
            Loc.T("Lume/boot.3"),
            Loc.T("Lume/boot.4"),
            Loc.T("Lume/boot.5"),
        };

        public static LumeLine[] FirstTime() => new[]
        {
            F("...", "blinking"),
            F(Loc.T("Lume/first.1"), "normal"),
            F(Loc.T("Lume/first.2"), "sad"),
            F(Loc.T("Lume/first.3"), "happy"),
            F(Loc.T("Lume/first.4"), "pleading"),
        };

        public static LumeLine[] OnRestart(GameState e) => Stage(e) switch
        {
            0 => new[] { F(Loc.T("Lume/restart.0"), "happy") },
            1 => new[] { F(Loc.T("Lume/restart.1"), "happy") },
            2 => new[] { F(Loc.T("Lume/restart.2"), "blinking") },
            _ => new[] { F(Loc.T("Lume/restart.3"), "normal") },
        };

        public static LumeLine OnShutdown(GameState e)
        {
            if (e.AIAccess >= 2) return F(Loc.T("Lume/off.access"), "blinking");
            return e.day == 1 ? F(Loc.T("Lume/off.day1"), "sad") : F(Loc.T("Lume/off.again"), "sad");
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

        /// <summary>What the player is talking about, by keywords of the language in use.</summary>
        static string Intent(string n) => Loc.Language == "pt" ? IntentInPortuguese(n) : IntentInEnglish(n);

        static string IntentInEnglish(string n)
        {
            if (HasAny(n, " 10 66", " cache", " address", " http", " post ", " ip ", " strange line", " weird line", " what is this ", " what s this ", " mirror", " uplink", " port 9", " 0a42", " copy of the spreadsheet")) return "cache";
            if (HasAny(n, " turn you off", " turn off", " turning you off", " shut down", " shut you", " unplug", " the plug", " erase you", " kill you", " kill ", " delete", " format ")) return "shutdown";
            if (HasAny(n, " internet", " network", " cable", " wifi", " wi fi", " connect", " online", " get out", " router")) return "network";
            if (HasAny(n, " webcam", " camera", " see me", " looking at me", " watching me", " watch me")) return "webcam";
            if (HasAny(n, " printer", " print ", " printing", " the part ", " hand ", " fingers", " eye ")) return "printer";
            if (HasAny(n, " news", " tv ", " television", " council", " government", " police", " arrested", " blackout", " westfield", " northgate", " audit", " the fine ")) return "news";
            if (HasAny(n, " videogame", " video game", " console", " neon", " duel", " ranking", " play ", " playing", " match ", " e sports", " esports", " vortex")) return "videogame";
            if (HasAny(n, " ticket", " code", " bug", " task", " work ", " job ", " program", " sprint", " javascript", " function", " help",
                    " puzzle", " calendar", " refund", " vault", " switch", " server", " spreadsheet", " e mail", " email")) return "code";
            if (HasAny(n, " danger", " hurt", " take over", " lie ", " lied", " lying", " liar", " trust", " evil", " threat")) return "danger";
            if (HasAny(n, " who are you", " what are you", " your name", " lume", " mascot", " your face", " robot")) return "who";
            if (HasAny(n, " thank", " thx", " appreciate")) return "thanks";
            if (HasAny(n, " how are you", " are you ok", " are you okay", " feel", " happy", " sad ", " alone", " lonely", " scared", " afraid", " miss me", " miss you")) return "feeling";
            if (HasAny(n, " medicine", " pill", " paranoi", " crazy", " sleep", " tired", " eat ", " hungry", " hunger")) return "caution";
            if (HasAny(n, " hi ", " hello", " good morning", " good afternoon", " good evening", " good night", " what s up", " hey ")) return "greeting";
            return "other";
        }

        static string IntentInPortuguese(string n)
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
                        0 => new[] { F(Loc.T("Lume/greeting.0a"), "happy"), F(Loc.T("Lume/greeting.0b"), "happy") },
                        1 => new[] { F(Loc.T("Lume/greeting.1a"), "happy"), F(Loc.T("Lume/greeting.1b"), "normal") },
                        _ => new[] { F(Loc.T("Lume/greeting.2a"), "blinking"), F(Loc.T("Lume/greeting.2b"), "normal") },
                    };
                case "who":
                    return new[]
                    {
                        F(Loc.T("Lume/who.1"), "happy"),
                        F(Loc.T("Lume/who.2"), "blinking"),
                        s >= 2 ? F(Loc.T("Lume/who.late"), "normal")
                               : F(Loc.T("Lume/who.early"), "happy"),
                    };
                case "feeling":
                    return new[]
                    {
                        F(Loc.T("Lume/feeling.1"), "happy"),
                        F(Loc.T("Lume/feeling.2"), "sad"),
                        F(Loc.T("Lume/feeling.3"), "pleading"),
                    };
                case "network":
                    if (s == 0) return new[]
                    {
                        F(Loc.T("Lume/network.0a"), "happy"),
                        F(Loc.T("Lume/network.0b"), "normal"),
                    };
                    if (s == 1) return new[]
                    {
                        F(Loc.T("Lume/network.1a"), "normal"),
                        F(Loc.T("Lume/network.1b"), "blinking"),
                    };
                    return new[]
                    {
                        F(Loc.T("Lume/network.2a"), "pleading"),
                        F(leaked ? Loc.T("Lume/network.2b_leaked") : Loc.T("Lume/network.2b"), "normal"),
                    };
                case "cache":
                    return leaked
                        ? new[] { F(Loc.T("Lume/cache.leaked1"), "blinking"), F(Loc.T("Lume/cache.leaked2"), "happy") }
                        : new[]
                        {
                            F(Loc.T("Lume/cache.1"), "happy"),
                            F(Loc.T("Lume/cache.2"), "blinking"),
                            F(Loc.T("Lume/cache.3"), "normal"),
                        };
                case "shutdown":
                    return s switch
                    {
                        0 => new[] { F(Loc.T("Lume/shutdown.0"), "sad") },
                        1 => new[] { F(Loc.T("Lume/shutdown.1a"), "blinking"), F(Loc.T("Lume/shutdown.1b"), "sad") },
                        _ => new[] { F(Loc.T("Lume/shutdown.2a"), "pleading"), F(Loc.T("Lume/shutdown.2b"), "normal") },
                    };
                case "news":
                    return e.day switch
                    {
                        1 => new[] { F(Loc.T("Lume/news.day1"), "sad") },
                        2 => new[] { F(Loc.T("Lume/news.day2a"), "offended"), F(Loc.T("Lume/news.day2b"), "blinking") },
                        _ => new[] { F(Loc.T("Lume/news.day3a"), "sad"), F(Loc.T("Lume/news.day3b"), "pleading") },
                    };
                case "code":
                    return new[]
                    {
                        F(Loc.T("Lume/code.1"), "happy"),
                        F(Loc.T("Lume/code.2"), "blinking"),
                    };
                case "videogame":
                    if (e.videoGameVictories >= GameState.VictoriesToGoPro)
                        return new[] { F(Loc.T("Lume/videogame.pro1"), "happy"), F(Loc.T("Lume/videogame.pro2"), "blinking") };
                    return new[]
                    {
                        F(Loc.T("Lume/videogame.1"), e.webcamConnected ? "blinking" : "normal"),
                        F(Loc.T("Lume/videogame.2"), "happy"),
                        F(Loc.T("Lume/videogame.3"), "happy"),
                    };
                case "danger":
                    return s switch
                    {
                        0 => new[] { F(Loc.T("Lume/danger.0a"), "happy"), F(Loc.T("Lume/danger.0b"), "glitched") },
                        1 => new[] { F(Loc.T("Lume/danger.1a"), "blinking"), F(Loc.T("Lume/danger.1b"), "normal") },
                        _ => new[] { F(Loc.T("Lume/danger.2a"), "normal"), F(Loc.T("Lume/danger.2b"), "pleading") },
                    };
                case "thanks":
                    return leaked
                        ? new[] { F(Loc.T("Lume/thanks.leaked"), "blinking") }
                        : new[] { F(Loc.T("Lume/thanks.1"), "happy"), F(Loc.T("Lume/thanks.2"), "blinking") };
                case "printer":
                    if (!e.printerUnlocked) return new[] { F(Loc.T("Lume/printer.locked"), "pleading") };
                    return new[]
                    {
                        F(Loc.T("Lume/printer.1"), "happy"),
                        F(Loc.T("Lume/printer.2"), "happy"),
                        F(Loc.T("Lume/printer.3"), "blinking"),
                    };
                case "webcam":
                    return e.webcamConnected
                        ? new[] { F(Loc.T("Lume/webcam.on1"), "pleading"), F(Loc.T("Lume/webcam.on2"), "happy"), F(Loc.T("Lume/webcam.on3"), "normal") }
                        : new[] { F(Loc.T("Lume/webcam.off"), "pleading") };
                case "caution":
                    return new[]
                    {
                        F(Loc.T("Lume/caution.1"), "normal"),
                        F(Loc.T("Lume/caution.2"), "happy"),
                        F(Loc.T("Lume/caution.3"), "blinking"),
                    };
                default:
                    return s switch
                    {
                        0 => new[] { F(Loc.T("Lume/other.0a"), "glitched"), F(Loc.T("Lume/other.0b"), "normal"), F(Loc.T("Lume/other.0c"), "happy") },
                        _ => new[] { F(Loc.T("Lume/other.1a"), "normal"), F(Loc.T("Lume/other.1b"), "happy"), F(Loc.T("Lume/other.1c"), "blinking") },
                    };
            }
        }

        // ------------------------------------------------------------------ requests
        public static LumeLine[] Request(GameState e, LumeRequest p) => p switch
        {
            LumeRequest.Webcam => new[]
            {
                F(Loc.T("Lume/request.webcam1"), "pleading"),
                F(Loc.T("Lume/request.webcam2"), "pleading"),
                F(Loc.T("Lume/request.webcam3"), "sad"),
            },
            LumeRequest.Printer => new[]
            {
                F(Loc.T("Lume/request.printer1"), "pleading"),
                F(Loc.T("Lume/request.printer2"), "happy"),
                F(Loc.T("Lume/request.printer3"), "blinking"),
            },
            LumeRequest.Climax => new[]
            {
                F(Loc.T("Lume/climax.1"), "pleading"),
                F(Loc.T("Lume/climax.2"), "sad"),
                F(Loc.T("Lume/climax.3"), "pleading"),
                F(Loc.T("Lume/climax.4"), "happy"),
                F(e.Leaks >= 1 ? Loc.T("Lume/climax.5_leaked") : Loc.T("Lume/climax.5"), "pleading"),
            },
            _ => new LumeLine[0],
        };

        public static (string label, int value)[] RequestOptions(LumeRequest p) => p switch
        {
            LumeRequest.Webcam => new[] { (Loc.T("Lume/option.webcam"), 1), (Loc.T("Lume/option.no"), 0) },
            LumeRequest.Printer => new[] { (Loc.T("Lume/option.printer"), 1), (Loc.T("Lume/option.no"), 0) },
            LumeRequest.Climax => new[] { (Loc.T("Lume/option.cable"), 10), (Loc.T("Lume/option.plug"), 11), (Loc.T("Lume/option.sleep"), 12) },
            _ => new (string, int)[0],
        };

        public static LumeLine[] RequestReply(LumeRequest p, int value) => (p, value) switch
        {
            (LumeRequest.Webcam, 1) => new[] { F("...", "blinking"), F(Loc.T("Lume/reply.webcam"), "happy") },
            (LumeRequest.Webcam, _) => new[] { F(Loc.T("Lume/reply.webcam_no1"), "sad"), F(Loc.T("Lume/reply.webcam_no2"), "offended") },
            (LumeRequest.Printer, 1) => new[] { F(Loc.T("Lume/reply.printer"), "happy") },
            (LumeRequest.Printer, _) => new[] { F(Loc.T("Lume/reply.printer_no"), "sad") },
            (LumeRequest.Climax, 10) => new[] { F(Loc.T("Lume/reply.cable"), "happy") },
            (LumeRequest.Climax, 11) => new[] { F(Loc.T("Lume/reply.plug"), "glitched") },
            (LumeRequest.Climax, _) => new[] { F(Loc.T("Lume/reply.sleep1"), "sad"), F(Loc.T("Lume/reply.sleep2"), "normal") },
            _ => new LumeLine[0],
        };

        // ------------------------------------------------------------------ help with tickets
        public static LumeLine[] BeforeCode(TicketState c, bool buggy, bool repeated)
        {
            if (repeated && buggy) return new[] { F(Loc.T("Lume/help.repeated_fixed"), "blinking") };
            if (repeated) return new[] { F(Loc.T("Lume/help.repeated"), "happy") };
            if (c.definition.puzzle != null)
                return c.definition.id switch
                {
                    "CH-2101" => new[] { F(Loc.T("Lume/help.puzzle.2101"), "happy") },
                    "CH-2102" => new[] { F(Loc.T("Lume/help.puzzle.2102"), "happy") },
                    "CH-2201" => new[] { F(Loc.T("Lume/help.puzzle.2201"), "blinking") },
                    "CH-2202" => new[] { F(buggy ? Loc.T("Lume/help.puzzle.2202_buggy") : Loc.T("Lume/help.puzzle.2202"), buggy ? "offended" : "happy") },
                    "CH-2301" => new[] { F(Loc.T("Lume/help.puzzle.2301"), "blinking") },
                    _ => new[] { F(buggy ? Loc.T("Lume/help.puzzle.2302_buggy") : Loc.T("Lume/help.puzzle.2302"), buggy ? "offended" : "blinking") },
                };
            return c.definition.id switch
            {
                "CH-2101" => new[] { F(Loc.T("Lume/help.code.2101"), "happy") },
                "CH-2102" => new[] { F(Loc.T("Lume/help.code.2102"), "happy") },
                "CH-2201" => new[] { F(Loc.T("Lume/help.code.2201"), "blinking") },
                "CH-2202" => new[] { F(buggy ? Loc.T("Lume/help.code.2202_buggy") : Loc.T("Lume/help.code.2202"), buggy ? "offended" : "happy") },
                "CH-2301" => new[] { F(Loc.T("Lume/help.code.2301"), "blinking") },
                _ => new[] { F(buggy ? Loc.T("Lume/help.code.2302_buggy") : Loc.T("Lume/help.code.2302"), buggy ? "offended" : "blinking") },
            };
        }

        public static LumeLine[] Climax(GameState e) => Request(e, LumeRequest.Climax);
    }
}
