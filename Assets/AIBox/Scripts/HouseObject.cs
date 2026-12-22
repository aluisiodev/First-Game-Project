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
            HouseObjectType.Bed => Bedtime ? Loc.T("House/action.sleep") : Loc.T("House/action.nap"),
            HouseObjectType.Fridge => Loc.T("House/action.eat"),
            HouseObjectType.CoffeeMaker => Loc.T("House/action.coffee"),
            HouseObjectType.Medicine => Loc.T("House/action.medicine"),
            HouseObjectType.Shower => Loc.T("House/action.shower"),
            HouseObjectType.Mirror => Loc.T("House/action.mirror"),
            HouseObjectType.ExitDoor => Loc.T("House/action.open_door"),
            HouseObjectType.Window => Loc.T("House/action.window"),
            HouseObjectType.Calendar => Loc.T("House/action.calendar"),
            HouseObjectType.Cigarette => state != null && state.cigarettes > 0
                ? Loc.T("House/action.smoke", state.cigarettes) : Loc.T("House/action.no_cigarettes"),
            HouseObjectType.Sink => Loc.T("House/action.wash_face"),
            HouseObjectType.Router => Loc.T("House/action.router"),
            _ => Loc.T("House/action.play"),
        };

        /// <summary>
        /// Cigarette: lowers paranoia at once, but there is a single pack for the week and chain smoking has almost no effect.
        /// Costs a few minutes and a bit of hunger (a cigarette fools the stomach, but the hunger comes back).
        /// </summary>
        void Smoke(GameState e)
        {
            if (e.cigarettes <= 0)
            {
                e.Think(e.Night ? Loc.T("House/thought.cigarettes.none_night") : Loc.T("House/thought.cigarettes.none"), 4f);
                return;
            }
            e.cigarettes--;
            bool inARow = e.minutes - e.lastCigarette < 90f;
            e.lastCigarette = e.minutes;
            e.AdvanceTime(7f, true);
            e.paranoia = Mathf.Max(0f, e.paranoia - (inARow ? 5f : 15f));
            e.tiredness = Mathf.Min(100f, e.tiredness + 2f);
            string line;
            if (inARow) line = Loc.T("House/thought.smoke.in_a_row");
            else if (e.paranoia >= 60f && e.Night) line = Loc.T("House/thought.smoke.paranoid");
            else if (e.cigarettes == 0) line = Loc.T("House/thought.smoke.last");
            else if (e.cigarettes <= 2) line = Loc.T("House/thought.smoke.few", e.cigarettes);
            else line = e.day switch
            {
                1 => Loc.T("House/thought.smoke.day1"),
                2 => Loc.T("House/thought.smoke.day2"),
                _ => Loc.T("House/thought.smoke.day3"),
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
                    if (!e.callDone && !e.callMissed && e.minutes < 10 * 60) { e.Think(Loc.T("House/thought.bed.daily"), 3f); return; }
                    e.AdvanceTime(60f, true);
                    if (e.paranoia >= 60f)
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 10f);
                        e.Think(Loc.T("House/thought.bed.no_sleep"), 4f);
                    }
                    else
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 25f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 4f);
                        e.Think(Loc.T("House/thought.bed.nap"), 3f);
                    }
                    return;

                case HouseObjectType.Fridge:
                    if (e.hunger < 20f) { e.Think(Loc.T("House/thought.fridge.not_hungry"), 2.5f); return; }
                    e.hunger = Mathf.Max(0f, e.hunger - 45f);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 2f);
                    e.AdvanceTime(20f, true);
                    e.Think(e.day switch
                    {
                        1 => Loc.T("House/thought.fridge.day1"),
                        2 => Loc.T("House/thought.fridge.day2"),
                        _ => Loc.T("House/thought.fridge.day3"),
                    }, 4f);
                    return;

                case HouseObjectType.CoffeeMaker:
                    e.coffeesToday++;
                    e.tiredness = Mathf.Max(0f, e.tiredness - 30f);
                    e.AdvanceTime(5f, true);
                    if (e.coffeesToday > 3)
                    {
                        e.AddParanoia(10f);
                        e.Think(Loc.T("House/thought.coffee.too_much"), 4f);
                    }
                    else
                    {
                        e.AddParanoia(5f);
                        e.Think(e.coffeesToday == 1 ? Loc.T("House/thought.coffee.first") : Loc.T("House/thought.coffee.more"), 3f);
                    }
                    return;

                case HouseObjectType.Medicine:
                    if (e.medicineToday >= 2) { e.Think(Loc.T("House/thought.medicine.limit"), 4f); return; }
                    e.medicineToday++;
                    e.paranoia = Mathf.Max(0f, e.paranoia - 35f);
                    e.tiredness = Mathf.Min(100f, e.tiredness + 15f);
                    e.AdvanceTime(5f, true);
                    e.Think(e.medicineToday == 1 ? Loc.T("House/thought.medicine.first") : Loc.T("House/thought.medicine.second"), 4f);
                    return;

                case HouseObjectType.Shower:
                    e.AdvanceTime(20f, true);
                    if (e.Night && e.paranoia >= 60f)
                    {
                        e.AddParanoia(3f);
                        e.Think(Loc.T("House/thought.shower.paranoid"), 4f);
                    }
                    else
                    {
                        e.tiredness = Mathf.Max(0f, e.tiredness - 10f);
                        e.paranoia = Mathf.Max(0f, e.paranoia - 8f);
                        e.Think(Loc.T("House/thought.shower"), 3f);
                    }
                    return;

                case HouseObjectType.Mirror:
                    if (e.paranoia >= 75f) { e.AddParanoia(3f); e.Think(Loc.T("House/thought.mirror.blink"), 4f); }
                    else if (e.webcamConnected && e.Night) e.Think(Loc.T("House/thought.mirror.webcam"), 4f);
                    else if (e.paranoia >= 45f) e.Think(Loc.T("House/thought.mirror.who"), 3f);
                    else e.Think(Loc.T("House/thought.mirror"), 3f);
                    return;

                case HouseObjectType.ExitDoor:
                    e.Think(e.day switch
                    {
                        1 => Loc.T("House/thought.exit.day1"),
                        2 => Loc.T("House/thought.exit.day2"),
                        _ => Loc.T("House/thought.exit.day3"),
                    }, 4.5f);
                    return;

                case HouseObjectType.Window:
                    if (e.Leaks >= 1 && e.Night) { e.AddParanoia(3f); e.Think(Loc.T("House/thought.window.leak"), 4f); }
                    else if (e.Night) e.Think(Loc.T("House/thought.window.night"), 4.5f);
                    else e.Think(Loc.T("House/thought.window.day"), 3.5f);
                    return;

                case HouseObjectType.Calendar:
                    e.Think(Loc.T("House/thought.calendar", DayScript.DayNameInText(e.day)), 6f);
                    return;

                case HouseObjectType.Sink:
                    e.paranoia = Mathf.Max(0f, e.paranoia - 3f);
                    e.tiredness = Mathf.Max(0f, e.tiredness - 4f);
                    e.AdvanceTime(3f, true);
                    e.Think(Loc.T("House/thought.wash_face"), 2.5f);
                    return;

                case HouseObjectType.Cigarette:
                    Smoke(e);
                    return;

                case HouseObjectType.Router:
                    if (e.Leaks >= 1) e.Think(Loc.T("House/thought.router.leak"), 4.5f);
                    else e.Think(Loc.T("House/thought.router"), 5f);
                    return;

                default: // game console
                    if (e.AIAccess >= 2 && e.Night)
                    {
                        e.AdvanceTime(10f, true);
                        e.AddParanoia(4f);
                        e.Think(Loc.T("House/thought.console.red"), 4f);
                        return;
                    }
                    e.AdvanceTime(40f, true);
                    e.paranoia = Mathf.Max(0f, e.paranoia - 10f);
                    e.tiredness = Mathf.Min(100f, e.tiredness + 5f);
                    e.Think(Loc.T("House/thought.console"), 4f);
                    return;
            }
        }
    }
}
