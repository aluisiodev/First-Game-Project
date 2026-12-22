using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AIBox
{
    /// <summary>A message in the team chat, in the Ponte app.</summary>
    public struct ChatMessage
    {
        public string author, text, color;
        public ChatMessage(string author, string text, string color) { this.author = author; this.text = text; this.color = color; }
    }

    /// <summary>Team chat messages: what arrives after the daily and the automatic replies from the coworkers.</summary>
    public static class ChatScript
    {
        public const string Kezia = "Kezia (PO)", Federico = "Federico (dev)";
        public static string Ivo => Loc.T("Story/chat.author.ivo");
        public static string SystemName => Loc.T("Story/chat.author.system");
        public const string SystemColor = "6b7d94";

        static string Private(string who) => Loc.T("Story/chat.private", who);

        static ChatMessage M(string author, string text, string color) => new ChatMessage(author, text, color);

        /// <summary>Messages that arrive right after the daily.</summary>
        public static List<ChatMessage> AfterCall(GameState e, int d)
        {
            var l = new List<ChatMessage>();
            if (d == 1)
            {
                l.Add(M(Ivo, Loc.T("Story/chat.day1.ivo"), CallScript.IvoColor));
                l.Add(M(Kezia, Loc.T("Story/chat.day1.kezia") +
                                (e.postponements > 0 ? Loc.T("Story/chat.day1.kezia_postponed") : ""), CallScript.KeziaColor));
                l.Add(M(Federico, Loc.T("Story/chat.day1.federico"), CallScript.FedericoColor));
                if (e.keziaKnows) l.Add(M(SystemName, Loc.T("Story/chat.day1.kezia_left"), SystemColor));
            }
            else if (d == 2)
            {
                l.Add(M(Ivo, Loc.T("Story/chat.day2.ivo"), CallScript.IvoColor));
                l.Add(M(Kezia, e.devMode ? Loc.T("Story/chat.day2.kezia_dev")
                    : Loc.T("Story/chat.day2.kezia"), CallScript.KeziaColor));
                l.Add(M(Federico, Loc.T("Story/chat.day2.federico"), CallScript.FedericoColor));
                if (e.federicoKnows) l.Add(M(Private(Federico), Loc.T("Story/chat.day2.federico_private"), CallScript.FedericoColor));
            }
            else
            {
                l.Add(M(Ivo, Loc.T("Story/chat.day3.ivo"), CallScript.IvoColor));
                l.Add(M(Kezia, Loc.T("Story/chat.day3.kezia"), CallScript.KeziaColor));
                l.Add(M(Federico, Loc.T("Story/chat.day3.federico"), CallScript.FedericoColor));
                if (e.federicoKnows) l.Add(M(Private(Federico), Loc.T("Story/chat.day3.federico_private"), CallScript.FedericoColor));
                if (e.keziaKnows) l.Add(M(Private(Kezia), Loc.T("Story/chat.day3.kezia_private"), CallScript.KeziaColor));
            }
            return l;
        }

        public static ChatMessage MissedCall(int d) => d switch
        {
            1 => M(Kezia, Loc.T("Story/chat.missed.day1"), CallScript.KeziaColor),
            2 => M(Federico, Loc.T("Story/chat.missed.day2"), CallScript.FedericoColor),
            _ => M(Ivo, Loc.T("Story/chat.missed.day3"), CallScript.IvoColor),
        };

        public static ChatMessage Approved(GameState e, string id) =>
            e.minutes >= 20 * 60
                ? M(SystemName, Loc.T("Story/chat.approved.tests", id), SystemColor)
                : M(Kezia, Loc.T("Story/chat.approved", id), CallScript.KeziaColor);

        // ------------------------------------------------------------------ replies
        /// <summary>Text without accents, lowercase, only letters/numbers separated by a space (with a space at both ends).</summary>
        public static string Normalize(string s)
        {
            var d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(" ");
            foreach (char ch in d)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (category == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            sb.Append(' ');
            return sb.ToString();
        }

        static bool HasAny(string n, params string[] terms)
        {
            foreach (var t in terms) if (n.Contains(t)) return true;
            return false;
        }

        /// <summary>Did the player mention their own AI in a monitored channel?</summary>
        public static bool TalksAboutOwnAI(string message)
        {
            var n = Normalize(message);
            if (Loc.Language != "pt")
                return HasAny(n, " artificial intelligence ", " my ai ", " an ai ", " own ai ", " have ai ", " homemade ai ", " illegal ai ", " local ai ", " unlicensed ai ", " lume ")
                    || (n.Contains(" ai ") && HasAny(n, " my ", " mine ", " i have ", " homemade ", " at home "));
            if (HasAny(n, " inteligencia artificial ", " minha ia ", " uma ia ", " tenho ia ", " ia propria ", " ia caseira ", " ia ilegal ", " ia local ", " lume ")) return true;
            return n.Contains(" ia ") && HasAny(n, " minha ", " tenho ", " propria ", " caseira ", " em casa ");
        }

        public static bool AsksToPostpone(string message) =>
            Loc.Language != "pt"
                ? HasAny(Normalize(message), " postpone", " delay", " deadline", " more time ", " fewer tickets ", " less tickets ", " take one off ", " extend ", " push back ", " next sprint ", " can t make it ", " cant make it ", " won t make it ", " can t finish ")
                : HasAny(Normalize(message), " adiar ", " adia ", " prazo ", " menos chamado", " demanda ", " tirar um ", " estender ", " nao vou conseguir ", " nao vou dar conta ");

        /// <summary>Automatic reply from a coworker. index cycles through the lines.</summary>
        public static ChatMessage Answer(GameState e, string message, int index)
        {
            var n = Normalize(message);
            bool night = e.minutes >= 20 * 60 || e.minutes < 7 * 60;
            string who;
            if (n.Contains(" kezia ")) who = Kezia;
            else if (n.Contains(" federico ")) who = Federico;
            else if (n.Contains(" ivo ")) who = Ivo;
            else if (HasAny(n, " vpn ", " 3h03 ", " 3 03 ")) who = Federico; // Federico is the one who knows about the VPN
            else who = (index % 3) switch { 0 => Kezia, 1 => Federico, _ => Ivo };

            if (night && who != Federico) return M(SystemName, Loc.T("Story/chat.offline", who), SystemColor);

            // The note on the notebook ("ask Federico if his VPN also drops at 3:03") has a real answer.
            if (who == Federico && HasAny(n, " vpn ", " 3h03 ", " 3 03 ", " 303 "))
                return M(Federico, Loc.T("Story/chat.vpn"), CallScript.FedericoColor);

            if (who == Kezia)
            {
                string[] f =
                {
                    Loc.T("Story/chat.kezia.1"),
                    Loc.T("Story/chat.kezia.2"),
                    Loc.T("Story/chat.kezia.3"),
                    Loc.T("Story/chat.kezia.4"),
                };
                return M(Kezia, f[index % f.Length], CallScript.KeziaColor);
            }
            if (who == Federico)
            {
                string[] f = night
                    ? new[] { Loc.T("Story/chat.federico.night1"), Loc.T("Story/chat.federico.night2"), Loc.T("Story/chat.federico.night3"), Loc.T("Story/chat.federico.night4") }
                    : new[] { Loc.T("Story/chat.federico.1"), Loc.T("Story/chat.federico.2"), Loc.T("Story/chat.federico.3"), Loc.T("Story/chat.federico.4") };
                return M(Federico, f[index % f.Length], CallScript.FedericoColor);
            }
            string[] r =
            {
                Loc.T("Story/chat.ivo.1"),
                Loc.T("Story/chat.ivo.2"),
                Loc.T("Story/chat.ivo.3"),
                Loc.T("Story/chat.ivo.4"),
            };
            return M(Ivo, r[index % r.Length], CallScript.IvoColor);
        }

        public static ChatMessage AINotice(bool second) => second
            ? M(Ivo, Loc.T("Story/chat.ai_notice.second"), CallScript.IvoColor)
            : M(Ivo, Loc.T("Story/chat.ai_notice.first"), CallScript.IvoColor);

        /// <summary>Reply to a request to postpone a ticket (works up to 2 times, then they refuse).</summary>
        public static ChatMessage PostponeReply(GameState e, out string postponed)
        {
            postponed = null;
            if (e.day >= 3)
                return M(Ivo, Loc.T("Story/chat.postpone.day3"), CallScript.IvoColor);
            if (e.minutes >= 20 * 60)
                return M(SystemName, Loc.T("Story/chat.offline", Kezia), SystemColor);
            if (e.postponements >= 2)
                return M(Kezia, Loc.T("Story/chat.postpone.limit"), CallScript.KeziaColor);

            foreach (var c in e.tickets)
            {
                if (c.definition.day != e.day || c.status != "Aberto") continue;
                postponed = c.definition.id; // the last one still open today
            }
            if (postponed == null)
                return M(Kezia, Loc.T("Story/chat.postpone.none"), CallScript.KeziaColor);
            return M(Kezia, Loc.T(e.postponements >= 1 ? "Story/chat.postpone.last" : "Story/chat.postpone.once", postponed), CallScript.KeziaColor);
        }
    }
}
