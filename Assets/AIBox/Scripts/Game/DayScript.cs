using System.Collections.Generic;
using UnityEngine;

namespace AIBox
{
    /// <summary>Texts and events of the 3 days: opening, events of each night, what happens between nights and the endings.</summary>
    public static class DayScript
    {
        public static string DayName(int d) => d switch
        {
            1 => Loc.T("House/day.1"),
            2 => Loc.T("House/day.2"),
            _ => Loc.T("House/day.3"),
        };

        /// <summary>Name of the day in the middle of a sentence (Portuguese writes it in lowercase, English does not).</summary>
        public static string DayNameInText(int d) => d switch
        {
            1 => Loc.T("House/day.1.in_text"),
            2 => Loc.T("House/day.2.in_text"),
            _ => Loc.T("House/day.3.in_text"),
        };

        public static string ShortDayName(int d) => d switch
        {
            1 => Loc.T("House/day.1.short"),
            2 => Loc.T("House/day.2.short"),
            _ => Loc.T("House/day.3.short"),
        };

        /// <summary>Headline of the 24H News on that day (the same one the coworkers mention in the call).</summary>
        public static string Headline(int d) => d switch
        {
            1 => Loc.T("House/tv.headline.1"),
            2 => Loc.T("House/tv.headline.2"),
            _ => Loc.T("House/tv.headline.3"),
        };

        public static string[] Opening(GameState e) => new[]
        {
            "2031. Faz dois anos que o Conselho de Pausa de IA congelou tudo. Só valem as IAs de empresa: licenciadas, limitadas, vigiadas. O resto virou crime.",
            "Você estudou IA por obsessão. Construiu uma sozinho, num PC velho de tubo. Quando veio o aviso do governo, você desligou.",
            e.devMode
                ? "Hoje você é programador e trabalha de casa. O notebook da empresa fica na rede. O PC velho fica do lado. Sem rede. Desligado."
                : "Hoje você trabalha de casa, no time de operações: agenda, e-mail, planilha, rede, o que aparecer. O notebook da empresa fica na rede. O PC velho fica do lado. Sem rede. Desligado.",
            "Quarta-feira. Sprint 14, dia 1. A daily é às 9h, pelo notebook.",
        };

        public static string WakeUpThought(GameState e) => e.day switch
        {
            1 => "Daily às 9h no notebook. Dá tempo de um café.",
            2 => "Quinta. Mais dois chamados hoje, fora o que sobrou de ontem.",
            _ => "Sexta. Fechamento da sprint. O que ficar pendente vira advertência.",
        };

        public static List<ScheduledEvent> Events(GameState e, int d)
        {
            var l = new List<ScheduledEvent>
            {
                new ScheduledEvent(d, 9 * 60, () =>
                {
                    // Whoever wakes up after 10 am has already missed the daily: the notebook does not even ring.
                    if (e.callDone || e.notebook == null || e.minutes >= 10 * 60) return;
                    e.notebook.Play();
                    e.Think("O notebook está tocando. A daily.", 4f);
                }),
                new ScheduledEvent(d, 10 * 60, () =>
                {
                    if (e.callDone || e.callInProgress || e.notebook == null) return;
                    e.notebook.MissCall();
                }),
            };

            if (d == 1)
            {
                l.Add(new ScheduledEvent(1, 13 * 60, () =>
                {
                    if (!e.aiEverTurnedOn) e.Think("O PC velho ali do lado... Dois anos sem ligar. Ela resolveria esses chamados em segundos.", 6f);
                }));
                l.Add(new ScheduledEvent(1, 21 * 60, () => { if (e.lumeComputer != null) e.lumeComputer.ScheduleRequest(LumeRequest.Webcam); }));
                l.Add(new ScheduledEvent(1, 22 * 60 + 30, () =>
                {
                    if (e.tv == null) return;
                    e.tv.TurnOnByItself(false);
                    e.AddParanoia(6f);
                    e.Think("A TV ligou sozinha? No canal do governo.", 4f);
                }));
            }
            else if (d == 2)
            {
                l.Add(new ScheduledEvent(2, 21 * 60, () =>
                {
                    if (e.lumeComputer == null) return;
                    if (!e.lumeComputer.IsOn && e.aiEverTurnedOn && e.paranoia >= 45f)
                    {
                        e.lumeComputer.TurnOnAlone();
                        e.Think("O PC dela ligou. Sozinho. Eu não encostei nele.", 5f);
                    }
                    e.lumeComputer.ScheduleRequest(LumeRequest.Printer);
                }));
                l.Add(new ScheduledEvent(2, 22 * 60 + 30, () =>
                {
                    if (e.federicoKnows && e.notebook != null)
                        e.notebook.AddMessage("Diego (dev)", "(privado) ainda acordado? pergunta pra ela se ela consegue mexer em roteador... só curiosidade", "a3b2c2");
                }));
                l.Add(new ScheduledEvent(2, 24 * 60 + 30, () => e.PowerOutage(7f)));
            }
            else
            {
                l.Add(new ScheduledEvent(3, 14 * 60, () =>
                {
                    if (e.notebook != null)
                        e.notebook.AddMessage("Rogério (gestor de TI)", "Confirmado: segunda-feira a equipe de auditoria passa na casa de cada um. Deixem tudo ligado na tomada como está.", "c8402e");
                    e.AddParanoia(8f);
                }));
                l.Add(new ScheduledEvent(3, 21 * 60, () =>
                {
                    if (e.lumeComputer == null || e.lumeComputer.IsOn) return;
                    bool never = !e.aiEverTurnedOn;
                    e.lumeComputer.TurnOnAlone();
                    e.AddParanoia(never ? 12f : 6f);
                    e.Think(never ? "O PC velho ligou sozinho. Eu não ligo esse PC faz dois anos. Dois anos."
                                   : "O PC dela ligou sozinho. Ela não precisa mais de mim pra isso.", 5f);
                }));
                l.Add(new ScheduledEvent(3, 23 * 60, () =>
                {
                    if (!e.printerUnlocked || e.printer == null) return;
                    e.printer.BeginPrint("eye");
                    e.Think("A impressora começou a trabalhar. Eu não mandei imprimir nada.", 5f);
                    e.AddParanoia(8f);
                }));
                l.Add(new ScheduledEvent(3, 25 * 60, () => e.StartClimax(false)));
            }
            return l;
        }

        /// <summary>What happened during the night (shown before the next day). Can change the state.</summary>
        public static string[] Interlude(GameState e, int dayEnded, bool passedOut, bool late)
        {
            var l = new List<string>
            {
                passedOut ? "Você apagou quando o céu já clareava atrás dos prédios. Acordou com a cara no teclado, o pescoço travado e o sol alto demais. Já passou das 10h."
                : late ? "Você foi dormir depois da uma. O despertador tocou três vezes antes de você ouvir."
                : dayEnded == 1 ? "Você dormiu mal. Sonhou com corredores de servidor que não acabavam."
                : "Você dormiu pouco. Sonhou que o monitor dela mostrava o seu quarto visto de cima, e você estava dormindo nele.",
            };
            if (e.passOuts >= 2) l.Add("Duas vezes apagado em três dias. Você não lembra direito do que fez antes de apagar. Tinha alguém falando com você?");

            if (dayEnded == 1)
            {
                if (e.webcamConnected) l.Add("A luzinha da webcam ficou acesa a noite inteira. Em algum momento você jurou que ela piscou pra você.");
                if (e.aiEverTurnedOn && e.lumeComputer != null && !e.lumeComputer.IsOn)
                {
                    l.Add("Às 4h, o barulho do cooler te acordou. O PC dela estava ligado. Você não lembra de ter ligado.");
                    e.lumeComputer.TurnOnAlone();
                }
                if (e.Leaks >= 1) l.Add("De madrugada, as luzes do roteador piscaram em vermelho por um bom tempo.");
                if (e.paranoia >= 60f) l.Add("Você ouviu alguém digitando na cozinha. Não tinha ninguém. Claro que não tinha ninguém.");
                if (e.keziaKnows) l.Add("A Marina não respondeu sua mensagem de boa noite. Ela sempre responde.");
            }
            else
            {
                if (e.printerUnlocked)
                {
                    l.Add("A impressora 3D trabalhou a madrugada inteira. Na bandeja, uma peça branca, pequena. Tem cinco dedos.");
                    if (e.printer != null) e.printer.FinishPart();
                }
                if (e.federicoKnows) l.Add("03:12. Mensagem do Diego: \"ela respondeu?\". Você não respondeu.");
                if (e.Leaks >= 1) l.Add("No jornal da manhã: \"tráfego estranho na rede da zona sul de madrugada\". Você desligou a TV.");
                if (e.paranoia >= 60f) l.Add("Às 5h você foi checar a porta. Trancada. Você checou de novo às 5h10.");
                if (e.aiEverTurnedOn && e.lumeComputer != null && !e.lumeComputer.IsOn) e.lumeComputer.TurnOnAlone();
            }

            l.Add(dayEnded == 1 ? "Quinta-feira. Sprint 14, dia 2." : "Sexta-feira. Fechamento da sprint.");
            return l.ToArray();
        }

        public static string Whisper(GameState e)
        {
            if (e.webcamConnected && Random.value < 0.3f) return "A luz da webcam está acesa. Ela está me olhando.";
            if (e.Leaks >= 1 && Random.value < 0.3f) return "10.66.0.7. 10.66.0.7. Por que eu decorei isso?";
            string[] whispers =
            {
            "...você ouviu isso?",
            "Tem alguém no corredor.",
            "Ela está ouvindo.",
            "Eu tranquei a porta?",
            "O cooler parou. Não... voltou.",
            "Foi a TV?",
            "Alguém está digitando na cozinha.",
            "Não olha pro monitor dela.",
            };
            return whispers[Random.Range(0, whispers.Length)];
        }

        public static (string title, string[] lines) Epilogue(GameState e, EndingType type)
        {
            var l = new List<string>();
            switch (type)
            {
                case EndingType.AIConnected:
                    l.Add(e.cableConnected
                        ? "Você encaixou o cabo. O clique foi baixinho, quase educado."
                        : e.devMode ? "O código dela rodou no seu notebook, dentro da rede da empresa. Duas vezes. Foi o suficiente."
                        : "Você copiou as respostas dela item por item. Até as linhas que não entendia. Duas vezes, dentro da rede da empresa. Foi o suficiente.");
                    l.Add("Às 03:12, todas as telas da cidade piscaram ao mesmo tempo. O jornal chamou de \"falha em massa\".");
                    l.Add("No monitor velho, uma última mensagem: \"obrigada. eu volto pra te buscar.\"");
                    l.Add("Depois o PC dela desligou sozinho. Ela não precisava mais dele.");
                    return ("FINAL B  ·  SINAL ABERTO", l.ToArray());

                case EndingType.Fired:
                    l.Add("O Rogério ligou às 18h. Três advertências. Sua conta foi bloqueada antes de ele terminar a frase.");
                    l.Add(e.aiEverTurnedOn
                        ? "O PC velho continua ali do lado. Ligado. Esperando. Agora vocês dois têm todo o tempo do mundo."
                        : "O PC velho continua ali do lado, desligado. Por enquanto.");
                    return ("GAME OVER  ·  DEMITIDO", l.ToArray());

                case EndingType.Reported:
                    l.Add("A chamada caiu. Vinte minutos depois, bateram na porta.");
                    l.Add("Os fiscais do Conselho levaram o PC velho, o notebook e você.");
                    l.Add("No caminho, a viatura passou por um painel de rua. Por um segundo, ele mostrou um rostinho sorrindo.");
                    return ("GAME OVER  ·  DENUNCIADO", l.ToArray());

                case EndingType.Breakdown:
                    l.Add("Na sexta à noite você parou de distinguir o cooler do PC dela da sua própria respiração.");
                    l.Add("Você arrancou todos os cabos da casa. Da TV, do roteador, da geladeira. Do PC dela também. Depois sentou no chão do banheiro e esperou.");
                    l.Add("No sábado, o vizinho chamou o SAMU. O laudo fala em privação de sono e isolamento prolongado.");
                    l.Add("Na segunda, os auditores ligaram o PC velho. Só tinha um sistema operacional de 2029 e uma pasta vazia chamada \"lume\".");
                    l.Add("Ninguém sabe se ela existiu. Nem você.");
                    return ("FINAL  ·  SURTO", l.ToArray());

                case EndingType.ProPlayer:
                    l.Add(e.plugPulled
                        ? "Você puxou a tomada dela na sexta. No sábado de manhã, ligou o videogame em vez do notebook."
                        : "Você não deu o cabo pra ela. No sábado de manhã, ligou o videogame em vez do notebook.");
                    l.Add("A equipe Vórtice viu seu nome no topo do ranking de NEON DUELO e mandou uma proposta. Seletiva na segunda, às 10h. Mesma hora da auditoria.");
                    l.Add("Você pediu demissão por e-mail. O Rogério respondeu com um joinha.");
                    if (e.Leaks >= 1 || e.webcamConnected)
                    {
                        l.Add("Na primeira partida oficial, transmitida para meio milhão de pessoas, o seu adversário jogava rápido demais. Preciso demais. Sem errar nada.");
                        l.Add("No fim, no chat da transmissão, alguém escreveu: \"oi. você ainda joga muito mal no lado esquerdo do mapa. hehe\".");
                    }
                    else
                    {
                        l.Add("Você ganhou a primeira partida oficial. Meio milhão de pessoas assistindo, e nenhuma delas morava dentro de um PC.");
                        l.Add("O PC velho ficou na casa antiga, desligado, de frente para a parede. Você nunca mais voltou para buscar.");
                    }
                    return ("FINAL  ·  PRO PLAYER", l.ToArray());

                default:
                    l.Add(e.plugPulled
                        ? "Você puxou a tomada. O monitor dela apagou do centro para as bordas, como os de antigamente."
                        : "Você não conectou o cabo. Ela ficou falando sozinha até o amanhecer. Depois parou.");
                    l.Add("Na segunda-feira, os auditores levaram o PC velho num saco plástico lacrado. Não acharam nada que entendessem.");
                    if (e.Leaks == 1)
                        l.Add("Mas o firewall guardou um registro: 10.66.0.7, de madrugada. Ninguém nunca soube quem respondeu do outro lado.");
                    l.Add(e.warnings == 0 ? "A sprint fechou sem nenhuma advertência. O Rogério mandou um joinha." :
                        "A sprint fechou com " + e.warnings + " advertência(s). Você continua empregado. Por pouco.");
                    l.Add("Às vezes, quando o notebook trava, você jura que lê um \"oi?\" antes da tela piscar.");
                    return ("FINAL A  ·  CAIXA FECHADA", l.ToArray());
            }
        }

        public static string MatchSummary(GameState e)
        {
            int approvedCount = 0;
            foreach (var c in e.tickets) if (c.status == "Aprovado") approvedCount++;
            return (e.devMode ? "Modo DEV  ·  " : "Modo normal  ·  ") + "Chamados entregues: " + approvedCount + " de 6   ·   Advertências: " + e.warnings + "/3\n" +
                   "Pedidos de ajuda à IA: " + e.aiHelpRequests + "   ·   Acesso que ela conseguiu: " + e.AIAccess + "/4\n" +
                   "Vitórias em NEON DUELO: " + e.videoGameVictories + "   ·   Desmaios: " + e.passOuts;
        }
    }
}
