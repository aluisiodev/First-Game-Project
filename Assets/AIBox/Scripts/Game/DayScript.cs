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
            Loc.T("Story/opening.1"),
            Loc.T("Story/opening.2"),
            e.devMode
                ? Loc.T("Story/opening.3.dev")
                : Loc.T("Story/opening.3"),
            Loc.T("Story/opening.4"),
        };

        public static string WakeUpThought(GameState e) => e.day switch
        {
            1 => Loc.T("Story/wake_up.day1"),
            2 => Loc.T("Story/wake_up.day2"),
            _ => Loc.T("Story/wake_up.day3"),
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
                    e.Think(Loc.T("Story/thought.notebook_ringing"), 4f);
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
                    if (!e.aiEverTurnedOn) e.Think(Loc.T("Story/thought.old_pc"), 6f);
                }));
                l.Add(new ScheduledEvent(1, 21 * 60, () => { if (e.lumeComputer != null) e.lumeComputer.ScheduleRequest(LumeRequest.Webcam); }));
                l.Add(new ScheduledEvent(1, 22 * 60 + 30, () =>
                {
                    if (e.tv == null) return;
                    e.tv.TurnOnByItself(false);
                    e.AddParanoia(6f);
                    e.Think(Loc.T("Story/thought.tv_alone"), 4f);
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
                        e.Think(Loc.T("Story/thought.pc_alone.day2"), 5f);
                    }
                    e.lumeComputer.ScheduleRequest(LumeRequest.Printer);
                }));
                l.Add(new ScheduledEvent(2, 22 * 60 + 30, () =>
                {
                    if (e.federicoKnows && e.notebook != null)
                        e.notebook.AddMessage(ChatScript.Federico, Loc.T("Story/message.federico.router"), "a3b2c2");
                }));
                l.Add(new ScheduledEvent(2, 24 * 60 + 30, () => e.PowerOutage(7f)));
            }
            else
            {
                l.Add(new ScheduledEvent(3, 14 * 60, () =>
                {
                    if (e.notebook != null)
                        e.notebook.AddMessage(ChatScript.Ivo, Loc.T("Story/message.ivo.audit"), "c8402e");
                    e.AddParanoia(8f);
                }));
                l.Add(new ScheduledEvent(3, 21 * 60, () =>
                {
                    if (e.lumeComputer == null || e.lumeComputer.IsOn) return;
                    bool never = !e.aiEverTurnedOn;
                    e.lumeComputer.TurnOnAlone();
                    e.AddParanoia(never ? 12f : 6f);
                    e.Think(never ? Loc.T("Story/thought.pc_alone.never")
                                   : Loc.T("Story/thought.pc_alone.day3"), 5f);
                }));
                l.Add(new ScheduledEvent(3, 23 * 60, () =>
                {
                    if (!e.printerUnlocked || e.printer == null) return;
                    e.printer.BeginPrint("eye");
                    e.Think(Loc.T("Story/thought.printer_alone"), 5f);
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
                passedOut ? Loc.T("Story/night.passed_out")
                : late ? Loc.T("Story/night.late")
                : dayEnded == 1 ? Loc.T("Story/night.day1")
                : Loc.T("Story/night.day2"),
            };
            if (e.passOuts >= 2) l.Add(Loc.T("Story/night.two_blackouts"));

            if (dayEnded == 1)
            {
                if (e.webcamConnected) l.Add(Loc.T("Story/night.webcam"));
                if (e.aiEverTurnedOn && e.lumeComputer != null && !e.lumeComputer.IsOn)
                {
                    l.Add(Loc.T("Story/night.fan"));
                    e.lumeComputer.TurnOnAlone();
                }
                if (e.Leaks >= 1) l.Add(Loc.T("Story/night.router"));
                if (e.paranoia >= 60f) l.Add(Loc.T("Story/night.typing"));
                if (e.keziaKnows) l.Add(Loc.T("Story/night.kezia"));
            }
            else
            {
                if (e.printerUnlocked)
                {
                    l.Add(Loc.T("Story/night.printer"));
                    if (e.printer != null) e.printer.FinishPart();
                }
                if (e.federicoKnows) l.Add(Loc.T("Story/night.federico"));
                if (e.Leaks >= 1) l.Add(Loc.T("Story/night.traffic"));
                if (e.paranoia >= 60f) l.Add(Loc.T("Story/night.door"));
                if (e.aiEverTurnedOn && e.lumeComputer != null && !e.lumeComputer.IsOn) e.lumeComputer.TurnOnAlone();
            }

            l.Add(dayEnded == 1 ? Loc.T("Story/night.next.day2") : Loc.T("Story/night.next.day3"));
            return l.ToArray();
        }

        public static string Whisper(GameState e)
        {
            if (e.webcamConnected && Random.value < 0.3f) return Loc.T("Story/whisper.webcam");
            if (e.Leaks >= 1 && Random.value < 0.3f) return Loc.T("Story/whisper.address");
            string[] whispers =
            {
            Loc.T("Story/whisper.1"),
            Loc.T("Story/whisper.2"),
            Loc.T("Story/whisper.3"),
            Loc.T("Story/whisper.4"),
            Loc.T("Story/whisper.5"),
            Loc.T("Story/whisper.6"),
            Loc.T("Story/whisper.7"),
            Loc.T("Story/whisper.8"),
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
                        ? Loc.T("Story/end.connected.cable")
                        : e.devMode ? Loc.T("Story/end.connected.dev")
                        : Loc.T("Story/end.connected.copied"));
                    l.Add(Loc.T("Story/end.connected.2"));
                    l.Add(Loc.T("Story/end.connected.3"));
                    l.Add(Loc.T("Story/end.connected.4"));
                    return (Loc.T("Story/end.connected.title"), l.ToArray());

                case EndingType.Fired:
                    l.Add(Loc.T("Story/end.fired.1"));
                    l.Add(e.aiEverTurnedOn
                        ? Loc.T("Story/end.fired.on")
                        : Loc.T("Story/end.fired.off"));
                    return (Loc.T("Story/end.fired.title"), l.ToArray());

                case EndingType.Reported:
                    l.Add(Loc.T("Story/end.reported.1"));
                    l.Add(Loc.T("Story/end.reported.2"));
                    l.Add(Loc.T("Story/end.reported.3"));
                    return (Loc.T("Story/end.reported.title"), l.ToArray());

                case EndingType.Breakdown:
                    l.Add(Loc.T("Story/end.breakdown.1"));
                    l.Add(Loc.T("Story/end.breakdown.2"));
                    l.Add(Loc.T("Story/end.breakdown.3"));
                    l.Add(Loc.T("Story/end.breakdown.4"));
                    l.Add(Loc.T("Story/end.breakdown.5"));
                    return (Loc.T("Story/end.breakdown.title"), l.ToArray());

                case EndingType.ProPlayer:
                    l.Add(e.plugPulled
                        ? Loc.T("Story/end.pro.plug")
                        : Loc.T("Story/end.pro.no_cable"));
                    l.Add(Loc.T("Story/end.pro.2"));
                    l.Add(Loc.T("Story/end.pro.3"));
                    if (e.Leaks >= 1 || e.webcamConnected)
                    {
                        l.Add(Loc.T("Story/end.pro.watched.1"));
                        l.Add(Loc.T("Story/end.pro.watched.2"));
                    }
                    else
                    {
                        l.Add(Loc.T("Story/end.pro.free.1"));
                        l.Add(Loc.T("Story/end.pro.free.2"));
                    }
                    return (Loc.T("Story/end.pro.title"), l.ToArray());

                default:
                    l.Add(e.plugPulled
                        ? Loc.T("Story/end.closed.plug")
                        : Loc.T("Story/end.closed.no_cable"));
                    l.Add(Loc.T("Story/end.closed.2"));
                    if (e.Leaks == 1)
                        l.Add(Loc.T("Story/end.closed.leak"));
                    l.Add(e.warnings == 0 ? Loc.T("Story/end.closed.clean") :
                        Loc.T("Story/end.closed.warnings", e.warnings));
                    l.Add(Loc.T("Story/end.closed.last"));
                    return (Loc.T("Story/end.closed.title"), l.ToArray());
            }
        }

        public static string MatchSummary(GameState e)
        {
            int approvedCount = 0;
            foreach (var c in e.tickets) if (c.status == "Aprovado") approvedCount++;
            return (e.devMode ? Loc.T("Story/summary.dev") : Loc.T("Story/summary.normal")) + "  ·  " +
                   Loc.T("Story/summary.numbers",
                       approvedCount, e.warnings, e.aiHelpRequests, e.AIAccess, e.videoGameVictories, e.passOuts);
        }
    }
}
