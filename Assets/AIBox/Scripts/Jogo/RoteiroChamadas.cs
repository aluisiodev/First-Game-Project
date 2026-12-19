using System;
using System.Collections.Generic;

namespace AIBox
{
    /// <summary>Uma resposta que o jogador pode escolher na chamada.</summary>
    public class OpcaoDialogo
    {
        public string texto;
        /// <summary>Próximo nó. Nulo = encerra a chamada.</summary>
        public string proximo;
        public Action efeito;
        public Func<bool> visivel;

        public OpcaoDialogo(string texto, string proximo, Action efeito = null, Func<bool> visivel = null)
        {
            this.texto = texto;
            this.proximo = proximo;
            this.efeito = efeito;
            this.visivel = visivel;
        }

        public bool Visivel => visivel == null || visivel();
    }

    /// <summary>Uma fala do colega e as respostas possíveis.</summary>
    public class NoDialogo
    {
        public Func<string> fala;
        public OpcaoDialogo[] opcoes;
        public Action aoEntrar;
    }

    /// <summary>Chamada de vídeo com UM colega (estilo Papers, Please: retrato, legenda, transcrição e respostas).</summary>
    public class Chamada
    {
        public string quem, cargo, corHex, assunto;
        /// <summary>marina, diego ou rogerio (nome do retrato).</summary>
        public string chaveRetrato;
        public readonly Dictionary<string, NoDialogo> nos = new Dictionary<string, NoDialogo>();
        public string inicio = "inicio";
    }

    /// <summary>
    /// As 3 dailies da sprint, uma por dia, cada uma com um colega de nível diferente.
    /// Contar da IA tem consequência conforme a hierarquia:
    /// colega dev (Diego) vira cúmplice; PO (Marina) registra advertência; gestor (Rogério) denuncia.
    /// </summary>
    public static class RoteiroChamadas
    {
        public const string CorMarina = "e8b04a", CorDiego = "a3b2c2", CorRogerio = "c8402e";

        public static Chamada DoDia(EstadoJogo e, int d) => d switch
        {
            1 => Marina(e),
            2 => Diego(e),
            _ => Rogerio(e),
        };

        static OpcaoDialogo O(string texto, string proximo, Action efeito = null, Func<bool> visivel = null)
            => new OpcaoDialogo(texto, proximo, efeito, visivel);

        static NoDialogo N(string fala, params OpcaoDialogo[] opcoes) => new NoDialogo { fala = () => fala, opcoes = opcoes };
        static NoDialogo N(Func<string> fala, params OpcaoDialogo[] opcoes) => new NoDialogo { fala = fala, opcoes = opcoes };

        static NoDialogo Entrando(this NoDialogo no, Action acao)
        {
            no.aoEntrar = acao;
            return no;
        }

        // ------------------------------------------------------------------ dia 1: Marina (PO)
        static Chamada Marina(EstadoJogo e)
        {
            var c = new Chamada { quem = "Marina Alves", cargo = "Product Owner", corHex = CorMarina, chaveRetrato = "marina", assunto = "Daily · Sprint 14" };
            var n = c.nos;
            n["inicio"] = N("Bom dia! Daily rapidinha, que às 9h15 eu tenho outra. Sprint 14: hoje entram o CH-2101 e o CH-2102, os dois para hoje. " +
                            "Ah, viu o jornal? Dois anos de Conselho de Pausa, e a multa para IA não licenciada dobrou.",
                O("Vi. Dobrar a multa não é exagero?", "noticia"),
                O("Dois chamados num dia é pesado. Dá para tirar um?", "reduzir"),
                O("E se alguém ainda tivesse uma IA própria em casa?", "hipotese"),
                O("Tudo certo. Vou começar.", "fim"));
            n["noticia"] = N("Exagero nada. Lembra de Curitiba? A IA caseira de um cara travou os elevadores do prédio inteiro. " +
                             "Eu prefiro o mundo devagar e inteiro.",
                O("Faz sentido.", "trabalho"),
                O("E se alguém ainda tivesse uma IA própria em casa?", "hipotese"));
            n["hipotese"] = N("Credo. Eu denunciava na hora. É regra da empresa, e tem a multa... Por quê? Você conhece alguém?",
                O("Não, só curiosidade.", "fim_frio"),
                O("Na verdade... eu tenho uma. Desligada.", "revelar"));
            n["revelar"] = N("Você está brincando, né? Me fala que está brincando.",
                O("Tô brincando. Foi mal.", "fim_frio", () => e.AdicionarParanoia(4f)),
                O("Não tô. Ela está aqui do lado. Desligada faz dois anos.", "revelar2"));
            n["revelar2"] = N("...Eu gosto de você, então vou fingir que não ouvi o resto. Mas a daily é gravada e eu sou obrigada a registrar " +
                              "uma advertência de conduta. Some com isso antes que alguém descubra. Por favor.",
                O("Entendi.", null)).Entrando(() =>
            {
                e.marinaSabe = true;
                e.Advertencia("conduta (falou de IA não licenciada na daily)");
            });
            n["reduzir"] = N("Hm. Tá bom, passo o CH-2102 para a próxima sprint. Só dessa vez, tá? O Rogério está de olho nessa sprint.",
                O("Valeu, Marina.", "fim")).Entrando(() => e.AdiarChamado("CH-2102"));
            n["trabalho"] = N("Então foco: o CH-2101 é prioridade, o relatório vai para a diretoria. Qualquer bloqueio, me chama no chat.",
                O("Combinado.", null));
            n["fim_frio"] = N("...Tá. Bom trabalho, então.",
                O("Encerrar chamada", null)).Entrando(() => e.AdicionarParanoia(3f));
            n["fim"] = N("Boa! Os chamados já estão na sua fila. Bom trabalho!",
                O("Até mais.", null));
            return c;
        }

        // ------------------------------------------------------------------ dia 2: Diego (colega dev)
        static Chamada Diego(EstadoJogo e)
        {
            var c = new Chamada { quem = "Diego Ramos", cargo = "Desenvolvedor", corHex = CorDiego, chaveRetrato = "diego", assunto = "Daily · Sprint 14" };
            var n = c.nos;
            n["inicio"] = N("E aí! A Marina ficou presa com o cliente, sobrou pra mim a daily. Hoje entram o CH-2201 e o CH-2202. " +
                            "Viu o apagão no data center de Osasco? A operadora jura que não foi IA.",
                O("Você acredita que não foi IA?", "noticia"),
                O(e.modoDev ? "Alguma dica para o CH-2201, do CPF?" : "Alguma dica para o CH-2201, do reembolso?", "dica"),
                O("A Marina adiou um chamado meu ontem. Você consegue adiar um?", "reduzir"),
                O("Diego, posso te contar uma coisa? Fica entre a gente.", "segredo"),
                O("Bora trabalhar.", "fim"));
            n["noticia"] = N("Acredito nada. Meu primo trabalha lá: os logs ficaram em branco por quarenta minutos. Em BRANCO, cara. " +
                             "Data center não esquece as coisas sozinho.",
                O("Isso é assustador.", "fim"),
                O("Posso te contar uma coisa? Fica entre a gente.", "segredo"));
            n["dica"] = N(e.modoDev
                    ? "CPF? Tira tudo que não é número. Tem que sobrar 11 dígitos, e não podem ser todos iguais. " +
                      "Depois, primeiro verificador: multiplica os 9 primeiros por 10, 9, 8... até 2, soma tudo e pega o resto da divisão por 11. " +
                      "Resto menor que 2, o dígito é 0; senão, é 11 menos o resto. O segundo é igual, com os 10 primeiros e pesos de 11 a 2."
                    : "Reembolso? Lê as regras do Financeiro devagar. Eles nunca pagam a mesma coisa duas vezes: se o hotel já incluía alguma coisa, " +
                      "o recibo avulso disso não entra. E não manda cópia da planilha pra lugar nenhum fora da empresa, que o Rogério surta.",
                O("Valeu, ajudou muito.", "fim"),
                O("Posso te contar uma coisa? Fica entre a gente.", "segredo"));
            n["reduzir"] = N("Eu? Cara, eu não mando nem no meu calendário. Pede pra Marina no chat, mas hoje ela está com o cliente.",
                O("Beleza.", "fim"));
            n["segredo"] = N("Fala. Se for sobre o Rogério ler os nossos privados, eu já sei.",
                O("Nada não, deixa pra lá.", "fim"),
                O("Eu tenho uma IA. Minha. Feita em casa.", "revelar"));
            n["revelar"] = N("...Sério? Tipo, sério mesmo? E ela funciona?",
                O("Funciona. Ela me ajudou com um chamado.", "revelar2", null, () => e.pedidosDeAjudaIA > 0),
                O("Funcionava. Está desligada faz dois anos.", "revelar2", null, () => e.pedidosDeAjudaIA == 0),
                O("Brincadeira. Tinha que ver a sua cara.", "fim", () => e.AdicionarParanoia(3f)));
            n["revelar2"] = N("Cara. CARA. Não conta pra mais ninguém, nem pra Marina. ...Mas, assim, se ela faz chamado, " +
                              "você não passa uns meus pra ela? Eu estou afogado. Ninguém ia saber.",
                O("Vou pensar.", "fim_cumplice"),
                O("Nem pensar, Diego. Esquece que eu falei.", "fim_cumplice")).Entrando(() =>
            {
                e.diegoSabe = true;
                e.AdicionarParanoia(5f);
            });
            n["fim_cumplice"] = N("Fechou. Boca de siri. Me chama no privado.",
                O("Encerrar chamada", null));
            n["fim"] = N("Valeu! Se travar em alguma coisa, me chama.",
                O("Até.", null));
            return c;
        }

        // ------------------------------------------------------------------ dia 3: Rogério (gestor de TI)
        static Chamada Rogerio(EstadoJogo e)
        {
            var c = new Chamada { quem = "Rogério Teles", cargo = "Gestor de TI", corHex = CorRogerio, chaveRetrato = "rogerio", assunto = "Fechamento · Sprint 14" };
            var n = c.nos;
            n["inicio"] = N(() =>
                {
                    int p = e.Pendentes();
                    string s = "Bom dia. Hoje fecha a sprint. ";
                    s += p == 0 ? "No sistema você está em dia. Mantenha assim. " :
                        "No sistema você tem " + p + (p == 1 ? " chamado em aberto. " : " chamados em aberto. ") +
                        "Tudo que estiver aberto quando você encerrar o dia vira advertência. ";
                    if (e.marinaSabe) s += "E a Marina registrou uma advertência de conduta sua na quarta. Espero que tenha sido um mal-entendido. ";
                    return s + "Viu o jornal hoje?";
                },
                O("Vi. O desenvolvedor preso em Guarulhos.", "noticia"),
                O("Dá para estender o prazo de algum chamado?", "reduzir"),
                O("Rogério, preciso te contar uma coisa.", "revelar"),
                O("Vou entregar tudo.", "fim"));
            n["noticia"] = N("Pois é. A diretoria aprovou ontem à noite: segunda-feira a auditoria passa na casa de todo mundo que trabalha remoto. " +
                             "Inventário de tudo que tem tomada.",
                O("Na casa de todo mundo?", "auditoria"),
                O("Entendido.", "fim")).Entrando(() => e.AdicionarParanoia(12f));
            n["auditoria"] = N("De todo mundo. Se você tiver alguma coisa que não devia, é melhor falar comigo antes deles. Tem alguma coisa?",
                O("Não. Nada.", "fim", () => e.AdicionarParanoia(5f)),
                O("Tem. Eu tenho uma IA em casa.", "revelar2"));
            n["reduzir"] = N("Não. O cliente tem data e eu tenho meta. Sem exceção para ninguém, nem para a Marina.",
                O("Entendido.", "fim"));
            n["revelar"] = N("Pode falar. Só lembrando que esta chamada é gravada.",
                O("Esquece, não é nada.", "fim", () => e.AdicionarParanoia(5f)),
                O("Eu tenho uma IA própria. Aqui em casa.", "revelar2"));
            n["revelar2"] = N("...Obrigado pela sinceridade. Fique onde está e não desligue nada da tomada. " +
                              "Pelo protocolo, eu sou obrigado a acionar o Conselho agora.",
                O("Rogério, espera...", null)).Entrando(() => e.denunciado = true);
            n["fim"] = N("Ok. Bom trabalho.",
                O("Até.", null));
            return c;
        }
    }
}
