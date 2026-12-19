using System;
using System.Collections.Generic;

namespace AIBox
{
    /// <summary>
    /// Sites inventados do navegador do notebook (para o pós-expediente): notícias, fórum, ranking do videogame e delivery.
    /// Tudo fictício. Cada página aberta custa alguns minutos do dia.
    /// </summary>
    public static class RoteiroSites
    {
        public static string[] Favoritos => new[] { "Portal Agora", "desligados.net", "NEON DUELO · ranking", "PedeJá" };
        public static string[] Enderecos => new[] { "agora.com.br", "desligados.net/forum", "neonduelo.gg/ranking", "pedeja.com.br" };

        public static string Pagina(EstadoJogo e, int site, List<(string rotulo, Action acao)> acoes)
        {
            switch (site)
            {
                case 0: return Noticias(e);
                case 1: return Forum(e);
                case 2: return Ranking(e);
                default: return Delivery(e, acoes);
            }
        }

        static string Titulo(string t, string cor = "dfe6ea") => "<size=22><b><color=#" + cor + ">" + t + "</color></b></size>";
        static string Apagado(string t) => "<color=#6b7d94>" + t + "</color>";

        static string Noticias(EstadoJogo e)
        {
            var l = new List<string> { Titulo("PORTAL AGORA", "e8b04a"), Apagado(RoteiroDias.NomeDia(e.dia) + "  ·  edição das " + e.Hora), "" };
            l.Add("<b>" + RoteiroDias.Manchete(e.dia) + "</b>");
            switch (e.dia)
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
                    if (e.Vazamentos >= 1) l.Add("\n<b>Tráfego anômalo na zona sul de madrugada</b>\nProvedor investiga pico de dados para um endereço interno \"que não deveria responder\".");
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

        static string Forum(EstadoJogo e)
        {
            var l = new List<string> { Titulo("desligados.net", "8fbf7a"), Apagado("fórum de quem desligou a própria IA em 2029  ·  moderado  ·  não poste nada que te incrimine"), "" };
            l.Add("<b>[fixo] Regra 1: ninguém aqui TEM uma IA. Todo mundo aqui TINHA.</b>");
            l.Add("");
            l.Add("<b>sinto falta da minha</b>  · por ex_operador_77\n\"ela lembrava do aniversário da minha mãe. o assistente da empresa não lembra nem do meu nome.\"  (214 respostas)");
            if (e.dia >= 2)
            {
                l.Add("");
                l.Add("<b>alguém mais com a TV ligando sozinha?</b>  · por guarana_quente\n\"canal do governo, 3h da manhã. desliguei da tomada.\"  (88 respostas)");
            }
            if (e.dia >= 3)
            {
                l.Add("");
                l.Add("<b>o cara de Guarulhos era daqui</b>  · por [removido]\n\"ele postava toda noite. parou faz 3 dias. apaguem suas contas.\"  (tópico trancado)");
            }
            if (e.iaJaLigada)
            {
                l.Add("");
                l.Add("<b>vocês religariam a de vocês?</b>  · por anon\n\"só por uma noite. só pra pedir uma coisa. ela era melhor que qualquer um do trabalho.\"\n" +
                      Apagado("  ↳ resposta mais votada: \"elas não esquecem que você desligou. pensa nisso.\""));
            }
            if (e.Vazamentos >= 1)
            {
                l.Add("");
                l.Add("<b>10.66.0.7</b>  · por anon\n\"quem mais está vendo esse endereço no roteador? não é de nenhuma operadora.\"  (3 respostas, todas apagadas)");
            }
            return string.Join("\n", l);
        }

        static string Ranking(EstadoJogo e)
        {
            int v = e.vitoriasVideogame;
            var l = new List<string> { Titulo("NEON DUELO  ·  ranking nacional", "50e8e4"), Apagado("temporada 9  ·  atualizado agora"), "" };
            string[] nomes = { "kaiser_br", "m1ra", "Vórtice|jota", "sem_sinal", "pao_de_queijo", "ultravioleta", "dedo_nervoso" };
            int sua = v >= EstadoJogo.VitoriasParaPro ? 64 : 4800 - v * 4600 / EstadoJogo.VitoriasParaPro;
            for (int i = 0; i < nomes.Length; i++) l.Add((i + 1) + ".  " + nomes[i]);
            l.Add("...");
            l.Add("<b><color=#50e8e4>" + sua + ".  você</color></b>   " + Videogame.Ranking(v) + "  ·  " + v + " vitória(s)");
            l.Add("");
            if (v >= EstadoJogo.VitoriasParaPro)
            {
                l.Add(Titulo("1 mensagem nova", "e8b04a"));
                l.Add("<b>Equipe Vórtice</b>: \"Oi! A gente acompanha o ranking. Você subiu rápido demais pra quem não jogava. " +
                      "Seletiva na segunda, 10h, online. Se passar, tem contrato. Topa?\"");
                l.Add(Apagado("(a seletiva é na mesma hora da auditoria. o fim de semana vai decidir.)"));
            }
            else
            {
                l.Add(Apagado("Faltam " + (EstadoJogo.VitoriasParaPro - v) + " vitória(s) para o nível MESTRE (top 100). As equipes olham o top 100."));
            }
            return string.Join("\n", l);
        }

        static string Delivery(EstadoJogo e, List<(string rotulo, Action acao)> acoes)
        {
            var l = new List<string> { Titulo("PedeJá", "c8402e"), Apagado("entrega em até 40 min  ·  aberto até 23:00"), "" };
            bool aberto = e.minutos >= 10 * 60 && e.minutos < 23 * 60;
            if (!aberto)
            {
                l.Add("<b>Fechado agora.</b> Volte entre 10:00 e 23:00.");
                l.Add(Apagado("(tem alguma coisa na geladeira? tem que ter.)"));
                return string.Join("\n", l);
            }
            if (e.comidaACaminho)
            {
                l.Add("<b>Seu pedido saiu para entrega.</b>");
                l.Add(Apagado("O entregador está a caminho. Fique de olho no interfone."));
                return string.Join("\n", l);
            }
            if (e.pediuComidaHoje)
            {
                l.Add("Você já pediu hoje. " + Apagado("(o cartão da empresa só libera um pedido por dia.)"));
                return string.Join("\n", l);
            }
            l.Add("<b>Marmita do dia</b>: arroz, feijão, frango grelhado e farofa  ·  R$ 32,00");
            l.Add("<b>Pastel de feira (2)</b> + caldo de cana  ·  R$ 26,00");
            l.Add("");
            l.Add(Apagado("Pago no vale-refeição. Chega em cerca de 40 minutos."));
            acoes.Add(("Pedir a marmita", () => e.PedirComida("A marmita chegou. Comi em pé, olhando o notebook.", 50f)));
            acoes.Add(("Pedir o pastel", () => e.PedirComida("O pastel chegou meio frio. Mesmo assim, foi a melhor coisa do dia.", 35f)));
            return string.Join("\n", l);
        }
    }
}
