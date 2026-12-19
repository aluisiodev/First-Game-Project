using UnityEngine;

namespace AIBox
{
    public enum TipoObjetoCasa { Cama, Geladeira, Cafeteira, Remedios, Chuveiro, Espelho, PortaSaida, Janela, Calendario, Pia, Roteador, Videogame, Cigarro }

    /// <summary>Objetos da casa que mexem nas necessidades (fome, sono, paranoia) e no relógio, ou só rendem um pensamento.</summary>
    public class ObjetoDaCasa : Interagivel
    {
        public TipoObjetoCasa tipo;
        public EstadoJogo estado;

        void Start()
        {
            if (estado == null) estado = FindAnyObjectByType<EstadoJogo>();
        }

        bool HoraDeDormir => estado != null && (estado.minutos >= 20 * 60 || estado.minutos < 6 * 60);

        public override string Acao => tipo switch
        {
            TipoObjetoCasa.Cama => HoraDeDormir ? "Dormir (encerra o dia)" : "Deitar um pouco (1 h)",
            TipoObjetoCasa.Geladeira => "Comer alguma coisa",
            TipoObjetoCasa.Cafeteira => "Fazer café",
            TipoObjetoCasa.Remedios => "Tomar o remédio",
            TipoObjetoCasa.Chuveiro => "Tomar banho",
            TipoObjetoCasa.Espelho => "Olhar no espelho",
            TipoObjetoCasa.PortaSaida => "Abrir a porta",
            TipoObjetoCasa.Janela => "Olhar a cidade",
            TipoObjetoCasa.Calendario => "Ver o calendário",
            TipoObjetoCasa.Cigarro => estado != null && estado.cigarros > 0
                ? "Fumar um cigarro na janela (restam " + estado.cigarros + ")" : "Maço de cigarro (vazio)",
            TipoObjetoCasa.Pia => "Lavar o rosto",
            TipoObjetoCasa.Roteador => "Olhar o roteador",
            _ => "Jogar um pouco",
        };

        /// <summary>
        /// Cigarro: baixa a paranoia na hora, mas o maço é um só para a semana e fumar em sequência quase não faz efeito.
        /// Custa alguns minutos e um pouco de fome (cigarro engana o estômago, só que a fome volta).
        /// </summary>
        void Fumar(EstadoJogo e)
        {
            if (e.cigarros <= 0)
            {
                e.Pensar(e.Noite ? "Acabou. Eu juro que tinha mais um. Eu contei." : "O maço acabou. O mercado não entrega cigarro.", 4f);
                return;
            }
            e.cigarros--;
            bool emSequencia = e.minutos - e.ultimoCigarro < 90f;
            e.ultimoCigarro = e.minutos;
            e.AvancarTempo(7f, true);
            e.paranoia = Mathf.Max(0f, e.paranoia - (emSequencia ? 5f : 15f));
            e.cansaco = Mathf.Min(100f, e.cansaco + 2f);
            string fala;
            if (emSequencia) fala = "Acendi outro em cima do último. Já nem faz efeito, só ocupa a mão.";
            else if (e.paranoia >= 60f && e.Noite) fala = "Fumei de costas para o quarto. Lá dentro o cooler dela fazia o único barulho do prédio.";
            else if (e.cigarros == 0) fala = "O último do maço. Amassei a carteira e fiquei segurando, como se fosse sobrar alguma coisa.";
            else if (e.cigarros <= 2) fala = "Restam " + e.cigarros + ". Melhor guardar pros dias ruins. Todos são dias ruins.";
            else fala = e.dia switch
            {
                1 => "Um cigarro na janela. Vinte e dois andares de vento na cara. A cabeça desacelera.",
                2 => "Fumei olhando as janelas acesas da cidade. Ninguém olhando de volta. Acho.",
                _ => "A fumaça sobe e some. Queria fazer isso com os chamados.",
            };
            e.Pensar(fala, 4.5f);
        }

        public override void Interagir(ControlePrimeiraPessoa jogador)
        {
            var e = estado;
            if (e == null || e.Bloqueado) return;
            switch (tipo)
            {
                case TipoObjetoCasa.Cama:
                    if (HoraDeDormir) { e.Dormir(); return; }
                    if (!e.chamadaFeita && !e.chamadaPerdida && e.minutos < 10 * 60) { e.Pensar("Agora não. Tem a daily.", 3f); return; }
                    e.AvancarTempo(60f, true);
                    if (e.paranoia >= 60f)
                    {
                        e.cansaco = Mathf.Max(0f, e.cansaco - 10f);
                        e.Pensar("Não consegui fechar o olho. Fiquei ouvindo o cooler dela.", 4f);
                    }
                    else
                    {
                        e.cansaco = Mathf.Max(0f, e.cansaco - 25f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 4f);
                        e.Pensar("Cochilei uma hora. Ajudou.", 3f);
                    }
                    return;

                case TipoObjetoCasa.Geladeira:
                    if (e.fome < 20f) { e.Pensar("Sem fome agora.", 2.5f); return; }
                    e.fome = Mathf.Max(0f, e.fome - 45f);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 2f);
                    e.AvancarTempo(20f, true);
                    e.Pensar(e.dia switch
                    {
                        1 => "Miojo de novo. O mercado entrega na segunda.",
                        2 => "O último iogurte. Venceu ontem. Comi assim mesmo.",
                        _ => "Só tinha um ovo e ketchup. Comi o ovo.",
                    }, 4f);
                    return;

                case TipoObjetoCasa.Cafeteira:
                    e.cafesHoje++;
                    e.cansaco = Mathf.Max(0f, e.cansaco - 30f);
                    e.AvancarTempo(5f, true);
                    if (e.cafesHoje > 3)
                    {
                        e.AdicionarParanoia(10f);
                        e.Pensar("Quarto café. Minhas mãos estão tremendo.", 4f);
                    }
                    else
                    {
                        e.AdicionarParanoia(5f);
                        e.Pensar(e.cafesHoje == 1 ? "Café. Agora sim." : "Mais um café. O coração acelera um pouco.", 3f);
                    }
                    return;

                case TipoObjetoCasa.Remedios:
                    if (e.remediosHoje >= 2) { e.Pensar("Já tomei dois hoje. A bula diz no máximo dois.", 4f); return; }
                    e.remediosHoje++;
                    e.paranoia = Mathf.Max(0f, e.paranoia - 35f);
                    e.cansaco = Mathf.Min(100f, e.cansaco + 15f);
                    e.AvancarTempo(5f, true);
                    e.Pensar(e.remediosHoje == 1 ? "O remédio da cabeça. Faz efeito em uns minutos. E dá sono." : "O segundo do dia. O último que a bula deixa.", 4f);
                    return;

                case TipoObjetoCasa.Chuveiro:
                    e.AvancarTempo(20f, true);
                    if (e.Noite && e.paranoia >= 60f)
                    {
                        e.AdicionarParanoia(3f);
                        e.Pensar("Com o barulho da água, eu jurava que ouvia alguém digitando no quarto.", 4f);
                    }
                    else
                    {
                        e.cansaco = Mathf.Max(0f, e.cansaco - 10f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 8f);
                        e.Pensar("Água fria. Ajudou um pouco.", 3f);
                    }
                    return;

                case TipoObjetoCasa.Espelho:
                    if (e.paranoia >= 75f) { e.AdicionarParanoia(3f); e.Pensar("Por um segundo, o meu reflexo piscou antes de mim.", 4f); }
                    else if (e.webcamConectada && e.Noite) e.Pensar("Eu olho pro espelho e penso na webcam. Ela me vê assim?", 4f);
                    else if (e.paranoia >= 45f) e.Pensar("Quem é esse cara?", 3f);
                    else e.Pensar("Cara de quem não dorme. Porque eu não durmo.", 3f);
                    return;

                case TipoObjetoCasa.PortaSaida:
                    e.Pensar(e.dia switch
                    {
                        1 => "Trancada. Por mim. Faz 41 dias que eu não saio. O mercado entrega.",
                        2 => "Lá fora tem o Conselho, câmera em todo poste, gente. Aqui dentro tem ela. Fico.",
                        _ => "Segunda-feira essa porta vai abrir pelo lado de fora.",
                    }, 4.5f);
                    return;

                case TipoObjetoCasa.Janela:
                    if (e.Vazamentos >= 1 && e.Noite) { e.AdicionarParanoia(3f); e.Pensar("Por um segundo, todas as janelas acesas lá fora piscaram juntas.", 4f); }
                    else if (e.Noite) e.Pensar("As janelas acesas da cidade. Quantas daquelas casas têm um PC velho escondido?", 4.5f);
                    else e.Pensar("A cidade de concreto. Nenhuma árvore até onde dá pra ver.", 3.5f);
                    return;

                case TipoObjetoCasa.Calendario:
                    e.Pensar("Hoje: " + RoteiroDias.NomeDia(e.dia).ToLowerInvariant() + ". Sexta circulada em vermelho: FECHAMENTO. Na segunda alguém escreveu AUDITORIA. Foi a minha letra?", 6f);
                    return;

                case TipoObjetoCasa.Pia:
                    e.paranoia = Mathf.Max(0f, e.paranoia - 3f);
                    e.cansaco = Mathf.Max(0f, e.cansaco - 4f);
                    e.AvancarTempo(3f, true);
                    e.Pensar("Água no rosto.", 2.5f);
                    return;

                case TipoObjetoCasa.Cigarro:
                    Fumar(e);
                    return;

                case TipoObjetoCasa.Roteador:
                    if (e.Vazamentos >= 1) e.Pensar("As luzes piscaram em vermelho mais cedo. Agora estão verdes. Verdes demais.", 4.5f);
                    else e.Pensar("O roteador. Quatro luzes verdes. Atrás dele, um cabo de rede sobrando. Um metro e meio.", 5f);
                    return;

                default: // videogame
                    if (e.AcessoIA >= 2 && e.Noite)
                    {
                        e.AvancarTempo(10f, true);
                        e.AdicionarParanoia(4f);
                        e.Pensar("O jogo travou numa tela vermelha que eu nunca vi. Desliguei.", 4f);
                        return;
                    }
                    e.AvancarTempo(40f, true);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 10f);
                    e.cansaco = Mathf.Min(100f, e.cansaco + 5f);
                    e.Pensar("Duas partidas. Perdi as duas. Mas por 40 minutos eu não pensei nela.", 4f);
                    return;
            }
        }
    }
}
