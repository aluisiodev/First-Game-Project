using System;
using System.Collections.Generic;

namespace AIBox
{
    /// <summary>An answer the player can choose in the call.</summary>
    public class DialogueOption
    {
        public string text;
        /// <summary>Next node. Null = ends the call.</summary>
        public string next;
        public Action effect;
        public Func<bool> visible;

        public DialogueOption(string text, string next, Action effect = null, Func<bool> visible = null)
        {
            this.text = text;
            this.next = next;
            this.effect = effect;
            this.visible = visible;
        }

        public bool Visible => visible == null || visible();
    }

    /// <summary>A line from the coworker and the possible answers.</summary>
    public class DialogueNode
    {
        public Func<string> line;
        public DialogueOption[] options;
        public Action onEnter;
    }

    /// <summary>Video call with ONE coworker (Papers, Please style: portrait, caption, transcript and answers).</summary>
    public class Call
    {
        public string who, role, colorHex, subject;
        /// <summary>kezia, federico or ivo (name of the portrait).</summary>
        public string portraitKey;
        public readonly Dictionary<string, DialogueNode> nodes = new Dictionary<string, DialogueNode>();
        public string start = "start";
    }

    /// <summary>
    /// The 3 dailies of the sprint, one per day, each with a coworker of a different level.
    /// Telling them about the AI has consequences according to the hierarchy:
    /// the fellow dev (Federico) becomes an accomplice; the PO (Kezia) files a warning; the manager (Ivo) reports the player.
    /// </summary>
    public static class CallScript
    {
        public const string KeziaColor = "e8b04a", FedericoColor = "a3b2c2", IvoColor = "c8402e";

        public static Call OfDay(GameState e, int d) => d switch
        {
            1 => Kezia(e),
            2 => Federico(e),
            _ => Ivo(e),
        };

        static DialogueOption O(string text, string next, Action effect = null, Func<bool> visible = null)
            => new DialogueOption(text, next, effect, visible);

        static DialogueNode N(string line, params DialogueOption[] options) => new DialogueNode { line = () => line, options = options };
        static DialogueNode N(Func<string> line, params DialogueOption[] options) => new DialogueNode { line = line, options = options };

        static DialogueNode Entering(this DialogueNode node, Action action)
        {
            node.onEnter = action;
            return node;
        }

        // ------------------------------------------------------------------ day 1: Kezia (PO)
        static Call Kezia(GameState e)
        {
            var c = new Call { who = "Kezia Silva", role = Loc.T("Story/call.role.po"), colorHex = KeziaColor, portraitKey = "kezia", subject = Loc.T("Story/call.subject.daily") };
            var n = c.nodes;
            n["start"] = N(Loc.T("Story/kezia.start"),
                O(Loc.T("Story/kezia.start.news"), "news"),
                O(Loc.T("Story/kezia.start.reduce"), "reduce"),
                O(Loc.T("Story/kezia.ask_hypothesis"), "hypothesis"),
                O(Loc.T("Story/kezia.start.end"), "end"));
            n["news"] = N(Loc.T("Story/kezia.news"),
                O(Loc.T("Story/kezia.news.work"), "work"),
                O(Loc.T("Story/kezia.ask_hypothesis"), "hypothesis"));
            n["hypothesis"] = N(Loc.T("Story/kezia.hypothesis"),
                O(Loc.T("Story/kezia.hypothesis.no"), "end_cold"),
                O(Loc.T("Story/kezia.hypothesis.yes"), "reveal"));
            n["reveal"] = N(Loc.T("Story/kezia.reveal"),
                O(Loc.T("Story/kezia.reveal.joke"), "end_cold", () => e.AddParanoia(4f)),
                O(Loc.T("Story/kezia.reveal.true"), "reveal2"));
            n["reveal2"] = N(Loc.T("Story/kezia.reveal2"),
                O(Loc.T("Story/kezia.reveal2.ok"), null)).Entering(() =>
            {
                e.keziaKnows = true;
                e.Warn(Loc.T("House/notice.warning.call"));
            });
            n["reduce"] = N(Loc.T("Story/kezia.reduce"),
                O(Loc.T("Story/kezia.reduce.thanks"), "end")).Entering(() => e.PostponeTicket("CH-2102"));
            n["work"] = N(Loc.T("Story/kezia.work"),
                O(Loc.T("Story/kezia.work.ok"), null));
            n["end_cold"] = N(Loc.T("Story/kezia.end_cold"),
                O(Loc.T("Story/call.hang_up"), null)).Entering(() => e.AddParanoia(3f));
            n["end"] = N(Loc.T("Story/kezia.end"),
                O(Loc.T("Story/kezia.end.bye"), null));
            return c;
        }

        // ------------------------------------------------------------------ day 2: Federico (fellow dev)
        static Call Federico(GameState e)
        {
            var c = new Call { who = "Federico Valdez", role = Loc.T("Story/call.role.dev"), colorHex = FedericoColor, portraitKey = "federico", subject = Loc.T("Story/call.subject.daily") };
            var n = c.nodes;
            n["start"] = N(Loc.T("Story/federico.start"),
                O(Loc.T("Story/federico.start.news"), "news"),
                O(e.devMode ? Loc.T("Story/federico.start.hint_dev") : Loc.T("Story/federico.start.hint"), "hint"),
                O(Loc.T("Story/federico.start.reduce"), "reduce"),
                O(Loc.T("Story/federico.start.secret"), "secret"),
                O(Loc.T("Story/federico.start.end"), "end"));
            n["news"] = N(Loc.T("Story/federico.news"),
                O(Loc.T("Story/federico.news.end"), "end"),
                O(Loc.T("Story/federico.ask_secret"), "secret"));
            n["hint"] = N(e.devMode
                    ? Loc.T("Story/federico.hint_dev")
                    : Loc.T("Story/federico.hint"),
                O(Loc.T("Story/federico.hint.thanks"), "end"),
                O(Loc.T("Story/federico.ask_secret"), "secret"));
            n["reduce"] = N(Loc.T("Story/federico.reduce"),
                O(Loc.T("Story/federico.reduce.ok"), "end"));
            n["secret"] = N(Loc.T("Story/federico.secret"),
                O(Loc.T("Story/federico.secret.no"), "end"),
                O(Loc.T("Story/federico.secret.yes"), "reveal"));
            n["reveal"] = N(Loc.T("Story/federico.reveal"),
                O(Loc.T("Story/federico.reveal.helped"), "reveal2", null, () => e.aiHelpRequests > 0),
                O(Loc.T("Story/federico.reveal.off"), "reveal2", null, () => e.aiHelpRequests == 0),
                O(Loc.T("Story/federico.reveal.joke"), "end", () => e.AddParanoia(3f)));
            n["reveal2"] = N(Loc.T("Story/federico.reveal2"),
                O(Loc.T("Story/federico.reveal2.think"), "end_accomplice"),
                O(Loc.T("Story/federico.reveal2.no"), "end_accomplice")).Entering(() =>
            {
                e.federicoKnows = true;
                e.AddParanoia(5f);
            });
            n["end_accomplice"] = N(Loc.T("Story/federico.end_accomplice"),
                O(Loc.T("Story/call.hang_up"), null));
            n["end"] = N(Loc.T("Story/federico.end"),
                O(Loc.T("Story/call.bye"), null));
            return c;
        }

        // ------------------------------------------------------------------ day 3: Ivo (IT manager)
        static Call Ivo(GameState e)
        {
            var c = new Call { who = "Ivo Huber", role = Loc.T("Story/call.role.manager"), colorHex = IvoColor, portraitKey = "ivo", subject = Loc.T("Story/call.subject.closing") };
            var n = c.nodes;
            n["start"] = N(() =>
                {
                    int p = e.PendingTickets();
                    string s = Loc.T("Story/ivo.start");
                    s += p == 0 ? Loc.T("Story/ivo.start.clean") :
                        (p == 1 ? Loc.T("Story/ivo.start.pending_one") : Loc.T("Story/ivo.start.pending", p)) +
                        Loc.T("Story/ivo.start.rule");
                    if (e.keziaKnows) s += Loc.T("Story/ivo.start.conduct");
                    return s + Loc.T("Story/ivo.start.question");
                },
                O(Loc.T("Story/ivo.start.news"), "news"),
                O(Loc.T("Story/ivo.start.reduce"), "reduce"),
                O(Loc.T("Story/ivo.start.reveal"), "reveal"),
                O(Loc.T("Story/ivo.start.end"), "end"));
            n["news"] = N(Loc.T("Story/ivo.news"),
                O(Loc.T("Story/ivo.news.audit"), "audit"),
                O(Loc.T("Story/ivo.ok"), "end")).Entering(() => e.AddParanoia(12f));
            n["audit"] = N(Loc.T("Story/ivo.audit"),
                O(Loc.T("Story/ivo.audit.no"), "end", () => e.AddParanoia(5f)),
                O(Loc.T("Story/ivo.audit.yes"), "reveal2"));
            n["reduce"] = N(Loc.T("Story/ivo.reduce"),
                O(Loc.T("Story/ivo.ok"), "end"));
            n["reveal"] = N(Loc.T("Story/ivo.reveal"),
                O(Loc.T("Story/ivo.reveal.no"), "end", () => e.AddParanoia(5f)),
                O(Loc.T("Story/ivo.reveal.yes"), "reveal2"));
            n["reveal2"] = N(Loc.T("Story/ivo.reveal2"),
                O(Loc.T("Story/ivo.reveal2.wait"), null)).Entering(() => e.reported = true);
            n["end"] = N(Loc.T("Story/ivo.end"),
                O(Loc.T("Story/call.bye"), null));
            return c;
        }
    }
}
