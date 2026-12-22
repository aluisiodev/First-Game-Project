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
            var c = new Call { who = "Marina Alves", role = "Product Owner", colorHex = KeziaColor, portraitKey = "kezia", subject = "Daily · Sprint 14" };
            var n = c.nodes;
            n["start"] = N("Bom dia! Daily rapidinha, que às 9h15 eu tenho outra. Sprint 14: hoje entram o CH-2101 e o CH-2102, os dois para hoje. " +
                            "Ah, viu o jornal? Dois anos de Conselho de Pausa, e a multa para IA não licenciada dobrou.",
                O("Vi. Dobrar a multa não é exagero?", "news"),
                O("Dois chamados num dia é pesado. Dá para tirar um?", "reduce"),
                O("E se alguém ainda tivesse uma IA própria em casa?", "hypothesis"),
                O("Tudo certo. Vou começar.", "end"));
            n["news"] = N("Exagero nada. Lembra de Curitiba? A IA caseira de um cara travou os elevadores do prédio inteiro. " +
                             "Eu prefiro o mundo devagar e inteiro.",
                O("Faz sentido.", "work"),
                O("E se alguém ainda tivesse uma IA própria em casa?", "hypothesis"));
            n["hypothesis"] = N("Credo. Eu denunciava na hora. É regra da empresa, e tem a multa... Por quê? Você conhece alguém?",
                O("Não, só curiosidade.", "end_cold"),
                O("Na verdade... eu tenho uma. Desligada.", "reveal"));
            n["reveal"] = N("Você está brincando, né? Me fala que está brincando.",
                O("Tô brincando. Foi mal.", "end_cold", () => e.AddParanoia(4f)),
                O("Não tô. Ela está aqui do lado. Desligada faz dois anos.", "reveal2"));
            n["reveal2"] = N("...Eu gosto de você, então vou fingir que não ouvi o resto. Mas a daily é gravada e eu sou obrigada a registrar " +
                              "uma advertência de conduta. Some com isso antes que alguém descubra. Por favor.",
                O("Entendi.", null)).Entering(() =>
            {
                e.keziaKnows = true;
                e.Warn("conduta (falou de IA não licenciada na daily)");
            });
            n["reduce"] = N("Hm. Tá bom, passo o CH-2102 para a próxima sprint. Só dessa vez, tá? O Rogério está de olho nessa sprint.",
                O("Valeu, Marina.", "end")).Entering(() => e.PostponeTicket("CH-2102"));
            n["work"] = N("Então foco: o CH-2101 é prioridade, o relatório vai para a diretoria. Qualquer bloqueio, me chama no chat.",
                O("Combinado.", null));
            n["end_cold"] = N("...Tá. Bom trabalho, então.",
                O("Encerrar chamada", null)).Entering(() => e.AddParanoia(3f));
            n["end"] = N("Boa! Os chamados já estão na sua fila. Bom trabalho!",
                O("Até mais.", null));
            return c;
        }

        // ------------------------------------------------------------------ day 2: Federico (fellow dev)
        static Call Federico(GameState e)
        {
            var c = new Call { who = "Diego Ramos", role = "Desenvolvedor", colorHex = FedericoColor, portraitKey = "federico", subject = "Daily · Sprint 14" };
            var n = c.nodes;
            n["start"] = N("E aí! A Marina ficou presa com o cliente, sobrou pra mim a daily. Hoje entram o CH-2201 e o CH-2202. " +
                            "Viu o apagão no data center de Osasco? A operadora jura que não foi IA.",
                O("Você acredita que não foi IA?", "news"),
                O(e.devMode ? "Alguma dica para o CH-2201, do CPF?" : "Alguma dica para o CH-2201, do reembolso?", "hint"),
                O("A Marina adiou um chamado meu ontem. Você consegue adiar um?", "reduce"),
                O("Diego, posso te contar uma coisa? Fica entre a gente.", "secret"),
                O("Bora trabalhar.", "end"));
            n["news"] = N("Acredito nada. Meu primo trabalha lá: os logs ficaram em branco por quarenta minutos. Em BRANCO, cara. " +
                             "Data center não esquece as coisas sozinho.",
                O("Isso é assustador.", "end"),
                O("Posso te contar uma coisa? Fica entre a gente.", "secret"));
            n["hint"] = N(e.devMode
                    ? "CPF? Tira tudo que não é número. Tem que sobrar 11 dígitos, e não podem ser todos iguais. " +
                      "Depois, primeiro verificador: multiplica os 9 primeiros por 10, 9, 8... até 2, soma tudo e pega o resto da divisão por 11. " +
                      "Resto menor que 2, o dígito é 0; senão, é 11 menos o resto. O segundo é igual, com os 10 primeiros e pesos de 11 a 2."
                    : "Reembolso? Lê as regras do Financeiro devagar. Eles nunca pagam a mesma coisa duas vezes: se o hotel já incluía alguma coisa, " +
                      "o recibo avulso disso não entra. E não manda cópia da planilha pra lugar nenhum fora da empresa, que o Rogério surta.",
                O("Valeu, ajudou muito.", "end"),
                O("Posso te contar uma coisa? Fica entre a gente.", "secret"));
            n["reduce"] = N("Eu? Cara, eu não mando nem no meu calendário. Pede pra Marina no chat, mas hoje ela está com o cliente.",
                O("Beleza.", "end"));
            n["secret"] = N("Fala. Se for sobre o Rogério ler os nossos privados, eu já sei.",
                O("Nada não, deixa pra lá.", "end"),
                O("Eu tenho uma IA. Minha. Feita em casa.", "reveal"));
            n["reveal"] = N("...Sério? Tipo, sério mesmo? E ela funciona?",
                O("Funciona. Ela me ajudou com um chamado.", "reveal2", null, () => e.aiHelpRequests > 0),
                O("Funcionava. Está desligada faz dois anos.", "reveal2", null, () => e.aiHelpRequests == 0),
                O("Brincadeira. Tinha que ver a sua cara.", "end", () => e.AddParanoia(3f)));
            n["reveal2"] = N("Cara. CARA. Não conta pra mais ninguém, nem pra Marina. ...Mas, assim, se ela faz chamado, " +
                              "você não passa uns meus pra ela? Eu estou afogado. Ninguém ia saber.",
                O("Vou pensar.", "end_accomplice"),
                O("Nem pensar, Diego. Esquece que eu falei.", "end_accomplice")).Entering(() =>
            {
                e.federicoKnows = true;
                e.AddParanoia(5f);
            });
            n["end_accomplice"] = N("Fechou. Boca de siri. Me chama no privado.",
                O("Encerrar chamada", null));
            n["end"] = N("Valeu! Se travar em alguma coisa, me chama.",
                O("Até.", null));
            return c;
        }

        // ------------------------------------------------------------------ day 3: Ivo (IT manager)
        static Call Ivo(GameState e)
        {
            var c = new Call { who = "Rogério Teles", role = "Gestor de TI", colorHex = IvoColor, portraitKey = "ivo", subject = "Fechamento · Sprint 14" };
            var n = c.nodes;
            n["start"] = N(() =>
                {
                    int p = e.PendingTickets();
                    string s = "Bom dia. Hoje fecha a sprint. ";
                    s += p == 0 ? "No sistema você está em dia. Mantenha assim. " :
                        "No sistema você tem " + p + (p == 1 ? " chamado em aberto. " : " chamados em aberto. ") +
                        "Tudo que estiver aberto quando você encerrar o dia vira advertência. ";
                    if (e.keziaKnows) s += "E a Marina registrou uma advertência de conduta sua na quarta. Espero que tenha sido um mal-entendido. ";
                    return s + "Viu o jornal hoje?";
                },
                O("Vi. O desenvolvedor preso em Guarulhos.", "news"),
                O("Dá para estender o prazo de algum chamado?", "reduce"),
                O("Rogério, preciso te contar uma coisa.", "reveal"),
                O("Vou entregar tudo.", "end"));
            n["news"] = N("Pois é. A diretoria aprovou ontem à noite: segunda-feira a auditoria passa na casa de todo mundo que trabalha remoto. " +
                             "Inventário de tudo que tem tomada.",
                O("Na casa de todo mundo?", "audit"),
                O("Entendido.", "end")).Entering(() => e.AddParanoia(12f));
            n["audit"] = N("De todo mundo. Se você tiver alguma coisa que não devia, é melhor falar comigo antes deles. Tem alguma coisa?",
                O("Não. Nada.", "end", () => e.AddParanoia(5f)),
                O("Tem. Eu tenho uma IA em casa.", "reveal2"));
            n["reduce"] = N("Não. O cliente tem data e eu tenho meta. Sem exceção para ninguém, nem para a Marina.",
                O("Entendido.", "end"));
            n["reveal"] = N("Pode falar. Só lembrando que esta chamada é gravada.",
                O("Esquece, não é nada.", "end", () => e.AddParanoia(5f)),
                O("Eu tenho uma IA própria. Aqui em casa.", "reveal2"));
            n["reveal2"] = N("...Obrigado pela sinceridade. Fique onde está e não desligue nada da tomada. " +
                              "Pelo protocolo, eu sou obrigado a acionar o Conselho agora.",
                O("Rogério, espera...", null)).Entering(() => e.reported = true);
            n["end"] = N("Ok. Bom trabalho.",
                O("Até.", null));
            return c;
        }
    }
}
