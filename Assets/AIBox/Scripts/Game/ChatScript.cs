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
        public const string Kezia = "Marina (PO)", Federico = "Diego (dev)", Ivo = "Rogério (gestor de TI)", SystemName = "Ponte";
        public const string SystemColor = "6b7d94";

        static ChatMessage M(string author, string text, string color) => new ChatMessage(author, text, color);

        /// <summary>Messages that arrive right after the daily.</summary>
        public static List<ChatMessage> AfterCall(GameState e, int d)
        {
            var l = new List<ChatMessage>();
            if (d == 1)
            {
                l.Add(M(Ivo, "Bom dia, equipe. Lembrando: a Sprint 14 fecha na sexta. Chamado aberto no fechamento vira advertência.", CallScript.IvoColor));
                l.Add(M(Kezia, "CH-2101 é prioridade, o relatório vai para a diretoria hoje." +
                                (e.postponements > 0 ? " O CH-2102 foi para a próxima sprint, como combinamos." : ""), CallScript.KeziaColor));
                l.Add(M(Federico, "alguém mais acha que a IA da empresa piorou? pedi um regex e ela me mandou um poema sobre regex", CallScript.FedericoColor));
                if (e.keziaKnows) l.Add(M(SystemName, "Marina (PO) saiu do canal #cafezinho.", SystemColor));
            }
            else if (d == 2)
            {
                l.Add(M(Ivo, "A diretoria está avaliando uma auditoria nos equipamentos de quem trabalha remoto. Aviso oficial em breve.", CallScript.IvoColor));
                l.Add(M(Kezia, e.devMode ? "Bom dia! CH-2201 e CH-2202 na fila. O do CPF é chato, mas a wiki tem o passo a passo."
                    : "Bom dia! CH-2201 e CH-2202 na fila. O do reembolso é chato, mas as regras do Financeiro estão no chamado.", CallScript.KeziaColor));
                l.Add(M(Federico, "o apagão de osasco derrubou meu docker 3 vezes ontem. coincidência? acho que não", CallScript.FedericoColor));
                if (e.federicoKnows) l.Add(M(Federico + " · privado", "então... sobre aquilo. ela consegue fazer o CH-2204? é meu. só pergunta.", CallScript.FedericoColor));
            }
            else
            {
                l.Add(M(Ivo, "Fechamento hoje. Quero tudo aprovado até o fim do dia. Segunda-feira, auditoria.", CallScript.IvoColor));
                l.Add(M(Kezia, "Últimos chamados: CH-2301 e CH-2302. Força, gente.", CallScript.KeziaColor));
                l.Add(M(Federico, "se alguém precisar de mim, tô fingindo que está tudo bem", CallScript.FedericoColor));
                if (e.federicoKnows) l.Add(M(Federico + " · privado", "apaga tudo antes de segunda. sério. eu apaguei o histórico das nossas conversas.", CallScript.FedericoColor));
                if (e.keziaKnows) l.Add(M(Kezia + " · privado", "Você se livrou daquilo? Não precisa responder. Só se livra.", CallScript.KeziaColor));
            }
            return l;
        }

        public static ChatMessage MissedCall(int d) => d switch
        {
            1 => M(Kezia, "Você não apareceu na daily. Tive que registrar a ausência. Os chamados de hoje estão na sua fila.", CallScript.KeziaColor),
            2 => M(Federico, "cara, você sumiu da daily e o Rogério viu. foi registrado. os chamados estão na fila.", CallScript.FedericoColor),
            _ => M(Ivo, "Ausência na daily de fechamento registrada. Os chamados continuam valendo.", CallScript.IvoColor),
        };

        public static ChatMessage Approved(GameState e, string id) =>
            e.minutes >= 20 * 60
                ? M(SystemName, id + " aprovado automaticamente pelos testes (revisão fora do horário).", SystemColor)
                : M(Kezia, "Aprovado o " + id + ". Valeu!", CallScript.KeziaColor);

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
            if (HasAny(n, " inteligencia artificial ", " minha ia ", " uma ia ", " tenho ia ", " ia propria ", " ia caseira ", " ia ilegal ", " ia local ", " lume ")) return true;
            return n.Contains(" ia ") && HasAny(n, " minha ", " tenho ", " propria ", " caseira ", " em casa ");
        }

        public static bool AsksToPostpone(string message) =>
            HasAny(Normalize(message), " adiar ", " adia ", " prazo ", " menos chamado", " demanda ", " tirar um ", " estender ", " nao vou conseguir ", " nao vou dar conta ");

        /// <summary>Automatic reply from a coworker. index cycles through the lines.</summary>
        public static ChatMessage Answer(GameState e, string message, int index)
        {
            var n = Normalize(message);
            bool night = e.minutes >= 20 * 60 || e.minutes < 7 * 60;
            string who;
            if (n.Contains(" marina ")) who = Kezia;
            else if (n.Contains(" diego ")) who = Federico;
            else if (n.Contains(" rogerio ")) who = Ivo;
            else if (HasAny(n, " vpn ", " 3h03 ")) who = Federico; // Federico is the one who knows about the VPN
            else who = (index % 3) switch { 0 => Kezia, 1 => Federico, _ => Ivo };

            if (night && who != Federico) return M(SystemName, who + " está offline.", SystemColor);

            // The note on the notebook ("ask Federico if his VPN also drops at 3:03") has a real answer.
            if (who == Federico && HasAny(n, " vpn ", " 3h03 ", " 3 03 ", " 303 "))
                return M(Federico, "cai sim, todo dia às 3h03. é a janela de manutenção: a VPN reinicia e o log de acesso fica uns 2 minutos parado. " +
                                "descobri sem querer. não espalha, o Rogério acha que ninguém percebe", CallScript.FedericoColor);

            if (who == Kezia)
            {
                string[] f =
                {
                    "Anotado! Qualquer bloqueio, me fala.",
                    "Pode mandar para revisão que eu olho rapidinho.",
                    "Estou com o cliente, respondo daqui a pouco!",
                    "Beleza. Foco nos chamados de hoje.",
                };
                return M(Kezia, f[index % f.Length], CallScript.KeziaColor);
            }
            if (who == Federico)
            {
                string[] f = night
                    ? new[] { "ainda acordado também? kkk", "eu não durmo mais, eu compilo", "vai dormir, cara. sério.", "a TV aqui ligou sozinha agora há pouco. normal, né?" }
                    : new[] { "kkkk real", "cara, eu estou afogado aqui", "você viu o jornal? está tudo muito esquisito", "manda um café pra cá" };
                return M(Federico, f[index % f.Length], CallScript.FedericoColor);
            }
            string[] r =
            {
                "Foco nos chamados, por favor.",
                "Conversa paralela no privado.",
                "Ok.",
                "Registrado.",
            };
            return M(Ivo, r[index % r.Length], CallScript.IvoColor);
        }

        public static ChatMessage AINotice(bool second) => second
            ? M(Ivo, "Segunda vez. Advertência registrada. Este canal é monitorado e o assunto é crime.", CallScript.IvoColor)
            : M(Ivo, "Lembrando a todos: falar de IA não licenciada nos canais da empresa é falta grave. Este canal é monitorado.", CallScript.IvoColor);

        /// <summary>Reply to a request to postpone a ticket (works up to 2 times, then they refuse).</summary>
        public static ChatMessage PostponeReply(GameState e, out string postponed)
        {
            postponed = null;
            if (e.day >= 3)
                return M(Ivo, "Não. Fechamento é hoje, sem exceção.", CallScript.IvoColor);
            if (e.minutes >= 20 * 60)
                return M(SystemName, "Marina (PO) está offline.", SystemColor);
            if (e.postponements >= 2)
                return M(Kezia, "Já tirei dois chamados seus nesta sprint. Não tenho mais como segurar com o Rogério, desculpa.", CallScript.KeziaColor);

            foreach (var c in e.tickets)
            {
                if (c.definition.day != e.day || c.status != "Aberto") continue;
                postponed = c.definition.id; // the last one still open today
            }
            if (postponed == null)
                return M(Kezia, "Os de hoje já estão encaminhados. Os atrasados eu não consigo mais mexer.", CallScript.KeziaColor);
            return M(Kezia, "Tá. Passei o " + postponed + " para a próxima sprint. " + (e.postponements >= 1 ? "Mas é a última vez, viu?" : "Só dessa vez!"), CallScript.KeziaColor);
        }
    }
}
