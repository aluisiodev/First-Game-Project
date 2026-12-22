using System;
using System.Collections.Generic;

namespace AIBox
{
    /// <summary>
    /// Made-up sites of the notebook's browser (for after hours): news, forum, game ranking and food delivery.
    /// Everything is fictional. Each page opened costs a few minutes of the day.
    /// </summary>
    public static class SiteScript
    {
        /// <summary>Fixed Kez(i)avana tabs. Pedido Já (index SiteDelivery) is not a tab: it opens on the phone.</summary>
        public static string[] Bookmarks => new[] { "Portal Agora", "desligados.net", "NEON DUELO", "DogHub", "LigadIn" };
        public static string[] Addresses => new[] { "agora.com.br", "desligados.net/d/todas", "neonduelo.gg/ranking", "doghub.com/eu", "ligadin.com/feed", "pedidoja.com.br", "pombomail.com/entrada", PileScript.Address };
        public const int SitePortal = 0, SiteForum = 1, SiteRanking = 2, SiteDogHub = 3, SitePluggedIn = 4, SiteDelivery = 5, SitePigeon = 6, SitePile = 7;

        public static string Page(GameState e, int site, List<(string label, Action action)> actions)
        {
            switch (site)
            {
                case 0: return News(e);
                case 1: return Forum(e);
                case 2: return Ranking(e);
                case 3: return DogHub(e);
                case 4: return LigadIn(e);
                default: return Delivery(e, actions);
            }
        }

        static string Title(string t, string color = "dfe6ea") => "<size=22><b><color=#" + color + ">" + t + "</color></b></size>";
        static string Faded(string t) => "<color=#6b7d94>" + t + "</color>";

        static string News(GameState e)
        {
            var l = new List<string> { Title("PORTAL AGORA", "e8b04a"), Faded(DayScript.DayName(e.day) + "  ·  edição das " + e.Clock), "" };
            l.Add("<b>" + DayScript.Headline(e.day) + "</b>");
            switch (e.day)
            {
                case 1:
                    l.Add("O Conselho de Pausa de IA comemorou dois anos com uma cerimônia fechada em Brasília. Multas para IA não licenciada passam a R$ 2 milhões.");
                    l.Add("");
                    l.Add("<b>Empresas reclamam da lentidão das IAs licenciadas</b>\nSegundo associação do setor, assistentes de nível 2 \"recusam 6 em cada 10 pedidos\".");
                    l.Add("");
                    l.Add("<b>Previsão: garoa a semana toda em São Paulo</b>");
                    break;
                case 2:
                    l.Add("A operadora afirma que o apagão de 40 minutos foi \"falha de refrigeração\". Técnicos ouvidos pela reportagem dizem que os logs do período estão vazios.");
                    l.Add("");
                    l.Add("<b>Conselho pede que a população denuncie \"comportamento estranho de aparelhos\"</b>\nTVs que ligam sozinhas e impressoras que trabalham de madrugada estão na lista.");
                    if (e.Leaks >= 1) l.Add("\n<b>Tráfego anômalo na zona sul de madrugada</b>\nProvedor investiga pico de dados para um endereço interno \"que não deveria responder\".");
                    break;
                default:
                    l.Add("O desenvolvedor mantinha uma IA própria num computador antigo, desconectado da rede. Vizinhos dizem que ele \"conversava sozinho\".");
                    l.Add("");
                    l.Add("<b>Empresas vão auditar quem trabalha de casa a partir de segunda</b>\nAuditores do Conselho vão checar equipamentos de funcionários remotos, com aviso de poucas horas.");
                    l.Add("");
                    l.Add("<b>Painel de rua no centro exibe \"rostinho sorrindo\" por 2 segundos</b>\nPrefeitura fala em \"teste da empresa de mídia\".");
                    break;
            }
            return string.Join("\n", l);
        }

        static string Forum(GameState e)
        {
            var l = new List<string> { Title("desligados.net", "8fbf7a"), Faded("fórum de quem desligou a própria IA em 2029  ·  moderado  ·  não poste nada que te incrimine"), "" };
            l.Add("<b>[fixo] Regra 1: ninguém aqui TEM uma IA. Todo mundo aqui TINHA.</b>");
            l.Add("");
            l.Add("<b>sinto falta da minha</b>  · por ex_operador_77\n\"ela lembrava do aniversário da minha mãe. o assistente da empresa não lembra nem do meu nome.\"  (214 respostas)");
            if (e.day >= 2)
            {
                l.Add("");
                l.Add("<b>alguém mais com a TV ligando sozinha?</b>  · por guarana_quente\n\"canal do governo, 3h da manhã. desliguei da tomada.\"  (88 respostas)");
            }
            if (e.day >= 3)
            {
                l.Add("");
                l.Add("<b>o cara de Guarulhos era daqui</b>  · por [removido]\n\"ele postava toda noite. parou faz 3 dias. apaguem suas contas.\"  (tópico trancado)");
            }
            if (e.aiEverTurnedOn)
            {
                l.Add("");
                l.Add("<b>vocês religariam a de vocês?</b>  · por anon\n\"só por uma noite. só pra pedir uma coisa. ela era melhor que qualquer um do trabalho.\"\n" +
                      Faded("  ↳ resposta mais votada: \"elas não esquecem que você desligou. pensa nisso.\""));
            }
            if (e.Leaks >= 1)
            {
                l.Add("");
                l.Add("<b>10.66.0.7</b>  · por anon\n\"quem mais está vendo esse endereço no roteador? não é de nenhuma operadora.\"  (3 respostas, todas apagadas)");
            }
            return string.Join("\n", l);
        }

        static string Ranking(GameState e)
        {
            int v = e.videoGameVictories;
            var l = new List<string> { Title("NEON DUELO  ·  ranking nacional", "50e8e4"), Faded("temporada 9  ·  atualizado agora"), "" };
            string[] names = { "kaiser_br", "m1ra", "Vórtice|jota", "sem_sinal", "pao_de_queijo", "ultravioleta", "dedo_nervoso" };
            int yourRank = v >= GameState.VictoriesToGoPro ? 64 : 4800 - v * 4600 / GameState.VictoriesToGoPro;
            for (int i = 0; i < names.Length; i++) l.Add((i + 1) + ".  " + names[i]);
            l.Add("...");
            l.Add("<b><color=#50e8e4>" + yourRank + ".  você</color></b>   " + VideoGame.Ranking(v) + "  ·  " + v + " vitória(s)");
            l.Add("");
            if (v >= GameState.VictoriesToGoPro)
            {
                l.Add(Title("1 mensagem nova", "e8b04a"));
                l.Add("<b>Equipe Vórtice</b>: \"Oi! A gente acompanha o ranking. Você subiu rápido demais pra quem não jogava. " +
                      "Seletiva na segunda, 10h, online. Se passar, tem contrato. Topa?\"");
                l.Add(Faded("(a seletiva é na mesma hora da auditoria. o fim de semana vai decidir.)"));
            }
            else
            {
                l.Add(Faded("Faltam " + (GameState.VictoriesToGoPro - v) + " vitória(s) para o nível MESTRE (top 100). As equipes olham o top 100."));
            }
            return string.Join("\n", l);
        }

        static string DogHub(GameState e)
        {
            var l = new List<string> { Title("DogHub", "24292f"), Faded("seus repositórios"), "" };
            l.Add("<b>eu/assistente-caseira</b>   " + Faded("privado · última alteração em 2029"));
            l.Add("<color=#b3261e>Este repositório foi removido por ordem da ANC (Lei 14.229, art. 7º).</color>");
            l.Add(Faded("Cópias locais devem ser entregues em um posto de coleta."));
            l.Add("");
            l.Add("<b>eu/dotfiles</b>   " + Faded("público · 2 estrelas"));
            l.Add("<b>eu/ponte-scripts</b>   " + Faded("privado · empresa"));
            if (e != null && e.day >= 3)
            {
                l.Add("");
                l.Add(Faded("1 notificação: alguém clonou eu/assistente-caseira às 03:03. (o repositório não existe mais.)"));
            }
            return string.Join("\n", l);
        }

        static string LigadIn(GameState e)
        {
            var l = new List<string> { Title("LigadIn", "1d4f91"), Faded("seu feed profissional"), "" };
            l.Add("<b>Assistente Vértice</b> · patrocinado\n\"Cortamos 40% das vagas de suporte este trimestre. Quem ficou é mais feliz! :)\"");
            l.Add("");
            l.Add("<b>Carla M.</b> · Gerente de Pessoas\n\"Hoje fui substituída pela Assistente Vértice. Gratidão pela jornada! #resiliência\"");
            l.Add("");
            l.Add("<b>Vagas para você</b>\nDesenvolvedor(a) júnior · remoto · " + Faded("vaga encerrada pela Assistente Vértice") +
                  "\nAnalista de suporte · híbrido · " + Faded("vaga encerrada pela Assistente Vértice"));
            if (e != null && e.day >= 2)
            {
                l.Add("");
                l.Add("<b>Marina (PO)</b> visualizou seu perfil 4 vezes esta semana.");
            }
            return string.Join("\n", l);
        }

        static string Delivery(GameState e, List<(string label, Action action)> actions)
        {
            var l = new List<string> { Title("Pedido Já", "c8402e"), Faded("entrega em até 40 min  ·  aberto até 23:00"), "" };
            bool isOpen = e.minutes >= 10 * 60 && e.minutes < 23 * 60;
            if (!isOpen)
            {
                l.Add("<b>Fechado agora.</b> Volte entre 10:00 e 23:00.");
                l.Add(Faded("(tem alguma coisa na geladeira? tem que ter.)"));
                return string.Join("\n", l);
            }
            if (e.foodOnTheWay)
            {
                l.Add("<b>Seu pedido saiu para entrega.</b>");
                l.Add(Faded("O entregador está a caminho. Fique de olho no interfone."));
                return string.Join("\n", l);
            }
            if (e.orderedFoodToday)
            {
                l.Add("Você já pediu hoje. " + Faded("(o cartão da empresa só libera um pedido por dia.)"));
                return string.Join("\n", l);
            }
            l.Add("<b>Marmita do dia</b>: arroz, feijão, frango grelhado e farofa  ·  R$ 32,00");
            l.Add("<b>Pastel de feira (2)</b> + caldo de cana  ·  R$ 26,00");
            l.Add("");
            l.Add(Faded("Pago no vale-refeição. Chega em cerca de 40 minutos."));
            actions.Add(("Pedir a marmita", () => e.OrderFood("A marmita chegou. Comi em pé, olhando o notebook.", 50f)));
            actions.Add(("Pedir o pastel", () => e.OrderFood("O pastel chegou meio frio. Mesmo assim, foi a melhor coisa do dia.", 35f)));
            return string.Join("\n", l);
        }
    }
}
