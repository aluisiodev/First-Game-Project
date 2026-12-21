using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AIBox
{
    /// <summary>Uma mensagem do chat da equipe no app Ponte.</summary>
    public struct MensagemChat
    {
        public string autor, texto, cor;
        public MensagemChat(string autor, string texto, string cor) { this.autor = autor; this.texto = texto; this.cor = cor; }
    }

    /// <summary>Mensagens do chat da equipe: o que chega depois da daily e as respostas automáticas dos colegas.</summary>
    public static class RoteiroChat
    {
        public const string Marina = "Marina (PO)", Diego = "Diego (dev)", Rogerio = "Rogério (gestor de TI)", Sistema = "Ponte";
        public const string CorSistema = "6b7d94";

        static MensagemChat M(string autor, string texto, string cor) => new MensagemChat(autor, texto, cor);

        /// <summary>Mensagens que chegam logo depois da daily.</summary>
        public static List<MensagemChat> DepoisDaChamada(EstadoJogo e, int d)
        {
            var l = new List<MensagemChat>();
            if (d == 1)
            {
                l.Add(M(Rogerio, "Bom dia, equipe. Lembrando: a Sprint 14 fecha na sexta. Chamado aberto no fechamento vira advertência.", RoteiroChamadas.CorRogerio));
                l.Add(M(Marina, "CH-2101 é prioridade, o relatório vai para a diretoria hoje." +
                                (e.adiamentos > 0 ? " O CH-2102 foi para a próxima sprint, como combinamos." : ""), RoteiroChamadas.CorMarina));
                l.Add(M(Diego, "alguém mais acha que a IA da empresa piorou? pedi um regex e ela me mandou um poema sobre regex", RoteiroChamadas.CorDiego));
                if (e.marinaSabe) l.Add(M(Sistema, "Marina (PO) saiu do canal #cafezinho.", CorSistema));
            }
            else if (d == 2)
            {
                l.Add(M(Rogerio, "A diretoria está avaliando uma auditoria nos equipamentos de quem trabalha remoto. Aviso oficial em breve.", RoteiroChamadas.CorRogerio));
                l.Add(M(Marina, e.modoDev ? "Bom dia! CH-2201 e CH-2202 na fila. O do CPF é chato, mas a wiki tem o passo a passo."
                    : "Bom dia! CH-2201 e CH-2202 na fila. O do reembolso é chato, mas as regras do Financeiro estão no chamado.", RoteiroChamadas.CorMarina));
                l.Add(M(Diego, "o apagão de osasco derrubou meu docker 3 vezes ontem. coincidência? acho que não", RoteiroChamadas.CorDiego));
                if (e.diegoSabe) l.Add(M(Diego + " · privado", "então... sobre aquilo. ela consegue fazer o CH-2204? é meu. só pergunta.", RoteiroChamadas.CorDiego));
            }
            else
            {
                l.Add(M(Rogerio, "Fechamento hoje. Quero tudo aprovado até o fim do dia. Segunda-feira, auditoria.", RoteiroChamadas.CorRogerio));
                l.Add(M(Marina, "Últimos chamados: CH-2301 e CH-2302. Força, gente.", RoteiroChamadas.CorMarina));
                l.Add(M(Diego, "se alguém precisar de mim, tô fingindo que está tudo bem", RoteiroChamadas.CorDiego));
                if (e.diegoSabe) l.Add(M(Diego + " · privado", "apaga tudo antes de segunda. sério. eu apaguei o histórico das nossas conversas.", RoteiroChamadas.CorDiego));
                if (e.marinaSabe) l.Add(M(Marina + " · privado", "Você se livrou daquilo? Não precisa responder. Só se livra.", RoteiroChamadas.CorMarina));
            }
            return l;
        }

        public static MensagemChat ChamadaPerdida(int d) => d switch
        {
            1 => M(Marina, "Você não apareceu na daily. Tive que registrar a ausência. Os chamados de hoje estão na sua fila.", RoteiroChamadas.CorMarina),
            2 => M(Diego, "cara, você sumiu da daily e o Rogério viu. foi registrado. os chamados estão na fila.", RoteiroChamadas.CorDiego),
            _ => M(Rogerio, "Ausência na daily de fechamento registrada. Os chamados continuam valendo.", RoteiroChamadas.CorRogerio),
        };

        public static MensagemChat Aprovado(EstadoJogo e, string id) =>
            e.minutos >= 20 * 60
                ? M(Sistema, id + " aprovado automaticamente pelos testes (revisão fora do horário).", CorSistema)
                : M(Marina, "Aprovado o " + id + ". Valeu!", RoteiroChamadas.CorMarina);

        // ------------------------------------------------------------------ respostas
        /// <summary>Texto sem acento, minúsculo, só letras/números separados por espaço (com espaço nas pontas).</summary>
        public static string Normalizar(string s)
        {
            var d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(" ");
            foreach (char ch in d)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            sb.Append(' ');
            return sb.ToString();
        }

        static bool Tem(string n, params string[] termos)
        {
            foreach (var t in termos) if (n.Contains(t)) return true;
            return false;
        }

        /// <summary>O jogador falou da própria IA num canal monitorado?</summary>
        public static bool FalaDaPropriaIA(string mensagem)
        {
            var n = Normalizar(mensagem);
            if (Tem(n, " inteligencia artificial ", " minha ia ", " uma ia ", " tenho ia ", " ia propria ", " ia caseira ", " ia ilegal ", " ia local ", " lume ")) return true;
            return n.Contains(" ia ") && Tem(n, " minha ", " tenho ", " propria ", " caseira ", " em casa ");
        }

        public static bool PedeAdiamento(string mensagem) =>
            Tem(Normalizar(mensagem), " adiar ", " adia ", " prazo ", " menos chamado", " demanda ", " tirar um ", " estender ", " nao vou conseguir ", " nao vou dar conta ");

        /// <summary>Resposta automática de um colega. indice gira entre as falas.</summary>
        public static MensagemChat Resposta(EstadoJogo e, string mensagem, int indice)
        {
            var n = Normalizar(mensagem);
            bool noite = e.minutos >= 20 * 60 || e.minutos < 7 * 60;
            string quem;
            if (n.Contains(" marina ")) quem = Marina;
            else if (n.Contains(" diego ")) quem = Diego;
            else if (n.Contains(" rogerio ")) quem = Rogerio;
            else if (Tem(n, " vpn ", " 3h03 ")) quem = Diego; // quem sabe da VPN é o Diego
            else quem = (indice % 3) switch { 0 => Marina, 1 => Diego, _ => Rogerio };

            if (noite && quem != Diego) return M(Sistema, quem + " está offline.", CorSistema);

            // A anotação do notebook ("perguntar pro Diego se a VPN cai às 3h03") tem resposta de verdade.
            if (quem == Diego && Tem(n, " vpn ", " 3h03 ", " 3 03 ", " 303 "))
                return M(Diego, "cai sim, todo dia às 3h03. é a janela de manutenção: a VPN reinicia e o log de acesso fica uns 2 minutos parado. " +
                                "descobri sem querer. não espalha, o Rogério acha que ninguém percebe", RoteiroChamadas.CorDiego);

            if (quem == Marina)
            {
                string[] f =
                {
                    "Anotado! Qualquer bloqueio, me fala.",
                    "Pode mandar para revisão que eu olho rapidinho.",
                    "Estou com o cliente, respondo daqui a pouco!",
                    "Beleza. Foco nos chamados de hoje.",
                };
                return M(Marina, f[indice % f.Length], RoteiroChamadas.CorMarina);
            }
            if (quem == Diego)
            {
                string[] f = noite
                    ? new[] { "ainda acordado também? kkk", "eu não durmo mais, eu compilo", "vai dormir, cara. sério.", "a TV aqui ligou sozinha agora há pouco. normal, né?" }
                    : new[] { "kkkk real", "cara, eu estou afogado aqui", "você viu o jornal? está tudo muito esquisito", "manda um café pra cá" };
                return M(Diego, f[indice % f.Length], RoteiroChamadas.CorDiego);
            }
            string[] r =
            {
                "Foco nos chamados, por favor.",
                "Conversa paralela no privado.",
                "Ok.",
                "Registrado.",
            };
            return M(Rogerio, r[indice % r.Length], RoteiroChamadas.CorRogerio);
        }

        public static MensagemChat AvisoIA(bool segunda) => segunda
            ? M(Rogerio, "Segunda vez. Advertência registrada. Este canal é monitorado e o assunto é crime.", RoteiroChamadas.CorRogerio)
            : M(Rogerio, "Lembrando a todos: falar de IA não licenciada nos canais da empresa é falta grave. Este canal é monitorado.", RoteiroChamadas.CorRogerio);

        /// <summary>Resposta a um pedido para adiar chamado (funciona até 2 vezes, depois recusam).</summary>
        public static MensagemChat RespostaAdiamento(EstadoJogo e, out string adiado)
        {
            adiado = null;
            if (e.dia >= 3)
                return M(Rogerio, "Não. Fechamento é hoje, sem exceção.", RoteiroChamadas.CorRogerio);
            if (e.minutos >= 20 * 60)
                return M(Sistema, "Marina (PO) está offline.", CorSistema);
            if (e.adiamentos >= 2)
                return M(Marina, "Já tirei dois chamados seus nesta sprint. Não tenho mais como segurar com o Rogério, desculpa.", RoteiroChamadas.CorMarina);

            foreach (var c in e.chamados)
            {
                if (c.def.dia != e.dia || c.status != "Aberto") continue;
                adiado = c.def.id; // o último aberto de hoje
            }
            if (adiado == null)
                return M(Marina, "Os de hoje já estão encaminhados. Os atrasados eu não consigo mais mexer.", RoteiroChamadas.CorMarina);
            return M(Marina, "Tá. Passei o " + adiado + " para a próxima sprint. " + (e.adiamentos >= 1 ? "Mas é a última vez, viu?" : "Só dessa vez!"), RoteiroChamadas.CorMarina);
        }
    }
}
