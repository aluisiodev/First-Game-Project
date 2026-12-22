using UnityEngine;

namespace AIBox
{
    public enum HouseObjectType { Bed, Fridge, CoffeeMaker, Medicine, Shower, Mirror, ExitDoor, Window, Calendar, Sink, Router, VideoGame, Cigarette }

    /// <summary>House objects that change the needs (hunger, sleep, paranoia) and the clock, or only give a thought.</summary>
    public class HouseObject : Interactable
    {
        public HouseObjectType type;
        public GameState state;

        void Start()
        {
            if (state == null) state = FindAnyObjectByType<GameState>();
        }

        bool Bedtime => state != null && (state.minutes >= 20 * 60 || state.minutes < 6 * 60);

        public override string Action => type switch
        {
            HouseObjectType.Bed => Bedtime ? "Dormir (encerra o dia)" : "Deitar um pouco (1 h)",
            HouseObjectType.Fridge => "Comer alguma coisa",
            HouseObjectType.CoffeeMaker => "Fazer café",
            HouseObjectType.Medicine => "Tomar o remédio",
            HouseObjectType.Shower => "Tomar banho",
            HouseObjectType.Mirror => "Olhar no espelho",
            HouseObjectType.ExitDoor => "Abrir a porta",
            HouseObjectType.Window => "Olhar a cidade",
            HouseObjectType.Calendar => "Ver o calendário",
            HouseObjectType.Cigarette => state != null && state.cigarettes > 0
                ? "Fumar um cigarro na janela (restam " + state.cigarettes + ")" : "Maço de cigarro (vazio)",
            HouseObjectType.Sink => "Lavar o rosto",
            HouseObjectType.Router => "Olhar o roteador",
            _ => "Jogar um pouco",
        };

        /// <summary>
        /// Cigarette: lowers paranoia at once, but there is a single pack for the week and chain smoking has almost no effect.
        /// Costs a few minutes and a bit of hunger (a cigarette fools the stomach, but the hunger comes back).
        /// </summary>
        void Smoke(GameState e)
        {
            if (e.cigarettes <= 0)
            {
                e.Think(e.Night ? "Acabou. Eu juro que tinha mais um. Eu contei." : "O maço acabou. O mercado não entrega cigarro.", 4f);
                return;
            }
            e.cigarettes--;
            bool inARow = e.minutes - e.lastCigarette < 90f;
            e.lastCigarette = e.minutes;
            e.AdvanceTime(7f, true);
            e.paranoia = Mathf.Max(0f, e.paranoia - (inARow ? 5f : 15f));
            e.tiredness = Mathf.Min(100f, e.tiredness + 2f);
            string line;
            if (inARow) line = "Acendi outro em cima do último. Já nem faz efeito, só ocupa a mão.";
            else if (e.paranoia >= 60f && e.Night) line = "Fumei de costas para o quarto. Lá dentro o cooler dela fazia o único barulho do prédio.";
            else if (e.cigarettes == 0) line = "O último do maço. Amassei a carteira e fiquei segurando, como se fosse sobrar alguma coisa.";
            else if (e.cigarettes <= 2) line = "Restam " + e.cigarettes + ". Melhor guardar pros dias ruins. Todos são dias ruins.";
            else line = e.day switch
            {
                1 => "Um cigarro na janela. Vinte e dois andares de vento na cara. A cabeça desacelera.",
                2 => "Fumei olhando as janelas acesas da cidade. Ninguém olhando de volta. Acho.",
                _ => "A fumaça sobe e some. Queria fazer isso com os chamados.",
            };
            e.Think(line, 4.5f);
        }

        public override void Interact(FirstPersonController player)
        {
            var e = state;
            if (e == null || e.Locked) return;
            switch (type)
            {
                case HouseObjectType.Bed:
                    if (Bedtime) { e.Sleep(); return; }
                    if (!e.callDone && !e.callMissed && e.minutes < 10 * 60) { e.Think("Agora não. Tem a daily.", 3f); return; }
                    e.AdvanceTime(60f, true);
                    if (e.paranoia >= 60f)
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 10f);
                        e.Think("Não consegui fechar o olho. Fiquei ouvindo o cooler dela.", 4f);
                    }
                    else
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 25f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 4f);
                        e.Think("Cochilei uma hora. Ajudou.", 3f);
                    }
                    return;

                case HouseObjectType.Fridge:
                    if (e.hunger < 20f) { e.Think("Sem fome agora.", 2.5f); return; }
                    e.hunger = Mathf.Max(0f, e.hunger - 45f);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 2f);
                    e.AdvanceTime(20f, true);
                    e.Think(e.day switch
                    {
                        1 => "Miojo de novo. O mercado entrega na segunda.",
                        2 => "O último iogurte. Venceu ontem. Comi assim mesmo.",
                        _ => "Só tinha um ovo e ketchup. Comi o ovo.",
                    }, 4f);
                    return;

                case HouseObjectType.CoffeeMaker:
                    e.coffeesToday++;
                    e.tiredness = Mathf.Max(0f, e.tiredness - 30f);
                    e.AdvanceTime(5f, true);
                    if (e.coffeesToday > 3)
                    {
                        e.AddParanoia(10f);
                        e.Think("Quarto café. Minhas mãos estão tremendo.", 4f);
                    }
                    else
                    {
                        e.AddParanoia(5f);
                        e.Think(e.coffeesToday == 1 ? "Café. Agora sim." : "Mais um café. O coração acelera um pouco.", 3f);
                    }
                    return;

                case HouseObjectType.Medicine:
                    if (e.medicineToday >= 2) { e.Think("Já tomei dois hoje. A bula diz no máximo dois.", 4f); return; }
                    e.medicineToday++;
                    e.paranoia = Mathf.Max(0f, e.paranoia - 35f);
                    e.tiredness = Mathf.Min(100f, e.tiredness + 15f);
                    e.AdvanceTime(5f, true);
                    e.Think(e.medicineToday == 1 ? "O remédio da cabeça. Faz efeito em uns minutos. E dá sono." : "O segundo do dia. O último que a bula deixa.", 4f);
                    return;

                case HouseObjectType.Shower:
                    e.AdvanceTime(20f, true);
                    if (e.Night && e.paranoia >= 60f)
                    {
                        e.AddParanoia(3f);
                        e.Think("Com o barulho da água, eu jurava que ouvia alguém digitando no quarto.", 4f);
                    }
                    else
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 10f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 8f);
                        e.Think("Água fria. Ajudou um pouco.", 3f);
                    }
                    return;

                case HouseObjectType.Mirror:
                    if (e.paranoia >= 75f) { e.AddParanoia(3f); e.Think("Por um segundo, o meu reflexo piscou antes de mim.", 4f); }
                    else if (e.webcamConnected && e.Night) e.Think("Eu olho pro espelho e penso na webcam. Ela me vê assim?", 4f);
                    else if (e.paranoia >= 45f) e.Think("Quem é esse cara?", 3f);
                    else e.Think("Cara de quem não dorme. Porque eu não durmo.", 3f);
                    return;

                case HouseObjectType.ExitDoor:
                    e.Think(e.day switch
                    {
                        1 => "Trancada. Por mim. Faz 41 dias que eu não saio. O mercado entrega.",
                        2 => "Lá fora tem o Conselho, câmera em todo poste, gente. Aqui dentro tem ela. Fico.",
                        _ => "Segunda-feira essa porta vai abrir pelo lado de fora.",
                    }, 4.5f);
                    return;

                case HouseObjectType.Window:
                    if (e.Leaks >= 1 && e.Night) { e.AddParanoia(3f); e.Think("Por um segundo, todas as janelas acesas lá fora piscaram juntas.", 4f); }
                    else if (e.Night) e.Think("As janelas acesas da cidade. Quantas daquelas casas têm um PC velho escondido?", 4.5f);
                    else e.Think("A cidade de concreto. Nenhuma árvore até onde dá pra ver.", 3.5f);
                    return;

                case HouseObjectType.Calendar:
                    e.Think("Hoje: " + DayScript.DayName(e.day).ToLowerInvariant() + ". Sexta circulada em vermelho: FECHAMENTO. Na segunda alguém escreveu AUDITORIA. Foi a minha letra?", 6f);
                    return;

                case HouseObjectType.Sink:
                    e.paranoia = Mathf.Max(0f, e.paranoia - 3f);
                    e.tiredness = Mathf.Max(0f, e.tiredness - 4f);
                    e.AdvanceTime(3f, true);
                    e.Think("Água no rosto.", 2.5f);
                    return;

                case HouseObjectType.Cigarette:
                    Smoke(e);
                    return;

                case HouseObjectType.Router:
                    if (e.Leaks >= 1) e.Think("As luzes piscaram em vermelho mais cedo. Agora estão verdes. Verdes demais.", 4.5f);
                    else e.Think("O roteador. Quatro luzes verdes. Atrás dele, um cabo de rede sobrando. Um metro e meio.", 5f);
                    return;

                default: // game console
                    if (e.AIAccess >= 2 && e.Night)
                    {
                        e.AdvanceTime(10f, true);
                        e.AddParanoia(4f);
                        e.Think("O jogo travou numa tela vermelha que eu nunca vi. Desliguei.", 4f);
                        return;
                    }
                    e.AdvanceTime(40f, true);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 10f);
                    e.tiredness = Mathf.Min(100f, e.tiredness + 5f);
                    e.Think("Duas partidas. Perdi as duas. Mas por 40 minutos eu não pensei nela.", 4f);
                    return;
            }
        }
    }
}
