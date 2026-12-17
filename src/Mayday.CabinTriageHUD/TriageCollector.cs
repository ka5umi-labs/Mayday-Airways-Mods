using System;
using System.Collections.Generic;
using System.Reflection;
using Mayday.Passengers;
using Mayday.Service;
using Mayday.Systems;
using Mirror;
using UnityEngine;

namespace Mayday.CabinTriageHUD
{
    internal sealed class TriageCollector
    {
        private static readonly Color ColCritical = new Color(0.96f, 0.26f, 0.24f, 1f);
        private static readonly Color ColHigh = new Color(0.98f, 0.62f, 0.16f, 1f);
        private static readonly Color ColMedium = new Color(0.28f, 0.78f, 0.96f, 1f);
        private static readonly Color ColLow = new Color(0.64f, 0.72f, 0.78f, 1f);

        private static readonly FieldInfo LavClogAgeField =
            typeof(LavSystem).GetField("clogAge", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo LavFilthAgeField =
            typeof(LavSystem).GetField("filthAge", BindingFlags.Instance | BindingFlags.NonPublic);

        // Client-side elapsed estimators when Mirror doesn't sync raw float timers to clients
        private float _clientClogStart = -1f;
        private float _clientFilthStart = -1f;
        private float _clientFireWarnStart = -1f;

        public int CriticalCount { get; private set; }
        public int HighCount { get; private set; }

        public void ResetEstimators()
        {
            _clientClogStart = -1f;
            _clientFilthStart = -1f;
            _clientFireWarnStart = -1f;
        }

        public void Collect(TriageConfig cfg, bool zh, List<TriageItem> results)
        {
            results.Clear();
            CriticalCount = 0;
            HighCount = 0;

            double netNow = NetworkTime.time;
            float monoNow = Time.unscaledTime;

            if (cfg.ShowEmergencies.Value)
                CollectEmergencies(zh, results);

            if (cfg.ShowGalley.Value)
                CollectGalley(zh, netNow, monoNow, results);

            if (cfg.ShowLavatory.Value)
                CollectLavatory(zh, monoNow, results);

            if (cfg.ShowPassengers.Value)
                CollectPassengers(zh, netNow, results);

            if (cfg.ShowMess.Value)
                CollectMess(zh, results);

            results.Sort();

            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Severity == TriageSeverity.Critical) CriticalCount++;
                else if (results[i].Severity == TriageSeverity.High) HighCount++;
            }
        }

        private void CollectEmergencies(bool zh, List<TriageItem> results)
        {
            // 1. Active FireNodes
            var fires = FireNode.All;
            if (fires != null)
            {
                for (int i = 0; i < fires.Count; i++)
                {
                    var f = fires[i];
                    if (f == null || f.Intensity <= 0.01f) continue;

                    int pct = Mathf.Clamp(Mathf.RoundToInt(f.Intensity * 100f), 1, 999);
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.Critical,
                        UrgencyScore = 1000f + f.Intensity * 100f,
                        Badge = TriageStrings.BadgeFire(zh),
                        Label = TriageStrings.LabelFire(zh, f.SourceTag),
                        TimerText = $"{pct}%",
                        AccentColor = ColCritical
                    });
                }
            }

            // 2. Engine Fires
            var engines = SysRefs.Engines;
            if (engines != null)
            {
                for (int i = 0; i < engines.Length; i++)
                {
                    var eng = engines[i];
                    if (eng == null) continue;
                    if (eng.OnFire || eng.FireIntensity > 0.05f)
                    {
                        int pct = Mathf.Clamp(Mathf.RoundToInt(eng.FireIntensity * 100f), 1, 100);
                        results.Add(new TriageItem
                        {
                            Severity = TriageSeverity.Critical,
                            UrgencyScore = 980f + pct,
                            Badge = TriageStrings.BadgeEngine(zh),
                            Label = TriageStrings.LabelEngineFire(zh, i + 1),
                            TimerText = $"{pct}%",
                            AccentColor = ColCritical
                        });
                    }
                }
            }

            // 3. Loose Doors & Depressurization
            var doors = SysRefs.Doors;
            if (doors != null)
            {
                if (doors.AnyLoose)
                {
                    int secs = Mathf.Max(0, doors.LooseSecondsLeft);
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.Critical,
                        UrgencyScore = 950f - secs,
                        Badge = TriageStrings.BadgeDoor(zh),
                        Label = TriageStrings.LabelLooseDoor(zh),
                        TimerText = secs > 0 ? $"{secs}s" : "!",
                        AccentColor = ColCritical
                    });
                }

                if (doors.Depressurized)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.Critical,
                        UrgencyScore = 920f,
                        Badge = TriageStrings.BadgeHull(zh),
                        Label = TriageStrings.LabelDepressurized(zh),
                        TimerText = "!",
                        AccentColor = ColCritical
                    });
                }
            }

            // 4. Hull Breach / Low Pressure
            var hull = SysRefs.Hull;
            if (hull != null)
            {
                if (hull.AnyBreach)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt(hull.CabinPressure * 100f), 0, 100);
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.Critical,
                        UrgencyScore = 910f + (100 - pct),
                        Badge = TriageStrings.BadgeHull(zh),
                        Label = TriageStrings.LabelHullBreach(zh),
                        TimerText = $"{pct}%",
                        AccentColor = ColCritical
                    });
                }
                else if (hull.PressureLow)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt(hull.CabinPressure * 100f), 0, 100);
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.High,
                        UrgencyScore = 800f + (100 - pct),
                        Badge = TriageStrings.BadgeHull(zh),
                        Label = TriageStrings.LabelLowPressure(zh),
                        TimerText = $"{pct}%",
                        AccentColor = ColHigh
                    });
                }
            }
        }

        private void CollectGalley(bool zh, double netNow, float monoNow, List<TriageItem> results)
        {
            var g = GalleySystem.Instance;
            if (g == null) return;

            // Fire Warning bitmask
            if (g.FireWarn != 0)
            {
                if (_clientFireWarnStart < 0f) _clientFireWarnStart = monoNow;
                int elapsed = Mathf.Max(0, Mathf.FloorToInt(monoNow - _clientFireWarnStart));
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Critical,
                    UrgencyScore = 890f + elapsed,
                    Badge = TriageStrings.BadgeGalley(zh),
                    Label = TriageStrings.LabelGalleyFireWarn(zh),
                    TimerText = $"{elapsed}s",
                    AccentColor = ColCritical
                });
            }
            else
            {
                _clientFireWarnStart = -1f;
            }

            // Electrical overload
            if (g.Overloading)
            {
                float left = Mathf.Max(0f, (float)(g.OverloadUntil - netNow));
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.High,
                    UrgencyScore = 820f,
                    Badge = TriageStrings.BadgeGalley(zh),
                    Label = TriageStrings.LabelGalleyOverload(zh),
                    TimerText = left > 0.1f ? $"{Mathf.CeilToInt(left)}s" : "!",
                    AccentColor = ColHigh
                });
            }

            // Oven state
            var oven = g.Oven;
            if (oven.jammed || oven.blasted)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.High,
                    UrgencyScore = 760f,
                    Badge = TriageStrings.BadgeOven(zh),
                    Label = TriageStrings.LabelOvenJammed(zh),
                    TimerText = "!",
                    AccentColor = ColHigh
                });
            }
            else if (oven.phase != GalleySystem.OvenPhaseIdle)
            {
                bool rumble = oven.phase >= GalleySystem.OvenPhaseRumble;
                bool hum = oven.phase == GalleySystem.OvenPhaseHum;
                double left = oven.endTime > 0.0 ? oven.endTime - netNow : 0.0;
                string timer = left > 0.0
                    ? $"{Mathf.CeilToInt((float)left)}s"
                    : (oven.duration > 0f ? $"{Mathf.CeilToInt(oven.duration)}s" : "...");

                results.Add(new TriageItem
                {
                    Severity = rumble ? TriageSeverity.Critical : (hum ? TriageSeverity.High : TriageSeverity.Medium),
                    UrgencyScore = rumble ? 870f : (hum ? 700f : 420f - (float)Math.Max(0.0, left)),
                    Badge = TriageStrings.BadgeOven(zh),
                    Label = rumble ? TriageStrings.LabelOvenRumble(zh) : TriageStrings.LabelOvenCook(zh),
                    TimerText = timer,
                    AccentColor = rumble ? ColCritical : (hum ? ColHigh : ColMedium)
                });
            }

            if (g.BrkOven > 0)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Medium,
                    UrgencyScore = 360f,
                    Badge = TriageStrings.BadgeOven(zh),
                    Label = TriageStrings.LabelOvenBroken(zh),
                    TimerText = $"x{g.BrkOven}",
                    AccentColor = ColMedium
                });
            }

            // Hot water machine
            var hw = g.HotWater;
            if (hw.running)
            {
                int elapsed = hw.since > 0.0 ? Mathf.Max(0, Mathf.FloorToInt((float)(netNow - hw.since))) : 0;
                bool urgent = elapsed >= 8 || hw.jammed || hw.blasted;
                results.Add(new TriageItem
                {
                    Severity = urgent ? TriageSeverity.High : TriageSeverity.Medium,
                    UrgencyScore = urgent ? 710f + elapsed : 390f + elapsed,
                    Badge = TriageStrings.BadgeHotWater(zh),
                    Label = TriageStrings.LabelHotWaterRun(zh),
                    TimerText = $"{elapsed}s",
                    AccentColor = urgent ? ColHigh : ColMedium
                });
            }

            if (g.BrkHotWater > 0 || hw.jammed || hw.blasted)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Medium,
                    UrgencyScore = 350f,
                    Badge = TriageStrings.BadgeHotWater(zh),
                    Label = TriageStrings.LabelHotWaterBroken(zh),
                    TimerText = "!",
                    AccentColor = ColMedium
                });
            }

            // Coffee machine
            var cof = g.Coffee;
            if (cof.phase != 0)
            {
                double left = cof.endTime > 0.0 ? cof.endTime - netNow : 0.0;
                results.Add(new TriageItem
                {
                    Severity = cof.jammed ? TriageSeverity.High : TriageSeverity.Medium,
                    UrgencyScore = cof.jammed ? 680f : 380f - (float)Math.Max(0.0, left),
                    Badge = TriageStrings.BadgeCoffee(zh),
                    Label = cof.jammed ? TriageStrings.LabelCoffeeBroken(zh) : TriageStrings.LabelCoffeeBrew(zh),
                    TimerText = left > 0.0 ? $"{Mathf.CeilToInt((float)left)}s" : "...",
                    AccentColor = cof.jammed ? ColHigh : ColMedium
                });
            }
            else if (g.BrkCoffee > 0)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Medium,
                    UrgencyScore = 340f,
                    Badge = TriageStrings.BadgeCoffee(zh),
                    Label = TriageStrings.LabelCoffeeBroken(zh),
                    TimerText = $"x{g.BrkCoffee}",
                    AccentColor = ColMedium
                });
            }

            if (g.BrkOutlet > 0)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Medium,
                    UrgencyScore = 330f,
                    Badge = TriageStrings.BadgeGalley(zh),
                    Label = TriageStrings.LabelOutletBroken(zh),
                    TimerText = "!",
                    AccentColor = ColMedium
                });
            }

            // Low supplies alerts (Cups / Capsules)
            if (GalleySystem.CupsLive && g.CupsLeft == 0)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Low,
                    UrgencyScore = 150f,
                    Badge = TriageStrings.BadgeGalley(zh),
                    Label = TriageStrings.LabelNoCups(zh),
                    TimerText = "0",
                    AccentColor = ColLow
                });
            }

            if (GalleySystem.CapsulesLive && g.CapsuleDoses == 0)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Low,
                    UrgencyScore = 140f,
                    Badge = TriageStrings.BadgeCoffee(zh),
                    Label = TriageStrings.LabelNoCapsules(zh),
                    TimerText = "0",
                    AccentColor = ColLow
                });
            }
        }

        private void CollectLavatory(bool zh, float monoNow, List<TriageItem> results)
        {
            var lav = LavSystem.Instance;
            if (lav == null) return;

            bool isHost = NetworkServer.active;

            if (lav.IsClogged || lav.Clog > 0)
            {
                float age = -1f;
                bool estimated = false;

                if (isHost && LavClogAgeField != null)
                {
                    try { age = (float)LavClogAgeField.GetValue(lav); } catch { age = -1f; }
                }

                if (age < 0f)
                {
                    if (_clientClogStart < 0f) _clientClogStart = monoNow;
                    age = monoNow - _clientClogStart;
                    estimated = true;
                }

                int secs = Mathf.Max(0, Mathf.FloorToInt(age));
                bool critical = secs >= 60;
                results.Add(new TriageItem
                {
                    Severity = critical ? TriageSeverity.Critical : TriageSeverity.High,
                    UrgencyScore = (critical ? 860f : 740f) + secs,
                    Badge = TriageStrings.BadgeLav(zh),
                    Label = TriageStrings.LabelLavClogged(zh),
                    TimerText = estimated ? $"~{secs}s" : $"{secs}s",
                    AccentColor = critical ? ColCritical : ColHigh
                });
            }
            else
            {
                _clientClogStart = -1f;
            }

            if (lav.FilthStage > 0)
            {
                float age = -1f;
                bool estimated = false;

                if (isHost && LavFilthAgeField != null)
                {
                    try { age = (float)LavFilthAgeField.GetValue(lav); } catch { age = -1f; }
                }

                if (age < 0f)
                {
                    if (_clientFilthStart < 0f) _clientFilthStart = monoNow;
                    age = monoNow - _clientFilthStart;
                    estimated = true;
                }

                int secs = Mathf.Max(0, Mathf.FloorToInt(age));
                bool high = lav.FilthStage >= 2 || secs >= 45;
                results.Add(new TriageItem
                {
                    Severity = high ? TriageSeverity.High : TriageSeverity.Medium,
                    UrgencyScore = (high ? 660f : 370f) + lav.FilthStage * 20f + secs * 0.5f,
                    Badge = TriageStrings.BadgeLav(zh),
                    Label = TriageStrings.LabelLavFilth(zh, lav.FilthStage),
                    TimerText = estimated ? $"~{secs}s" : $"{secs}s",
                    AccentColor = high ? ColHigh : ColMedium
                });
            }
            else
            {
                _clientFilthStart = -1f;
            }

            if (lav.LightBroken || lav.BulbBurstNow)
            {
                results.Add(new TriageItem
                {
                    Severity = TriageSeverity.Low,
                    UrgencyScore = 120f,
                    Badge = TriageStrings.BadgeLav(zh),
                    Label = TriageStrings.LabelLavLight(zh),
                    TimerText = "!",
                    AccentColor = ColLow
                });
            }
        }

        private void CollectPassengers(bool zh, double netNow, List<TriageItem> results)
        {
            var dir = PassengerDirector.Instance;
            if (dir == null) return;

            var paxList = dir.Passengers;
            if (paxList == null) return;

            for (int i = 0; i < paxList.Count; i++)
            {
                var p = paxList[i];
                if (p == null || !p.IsOnBoardState) continue;

                string seat = FormatSeat(p, zh);

                // 1. Critical / disruptive passenger states
                if (p.IsRevealedHijacker || p.State == PaxState.Hijacking)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.Critical,
                        UrgencyScore = 960f,
                        Badge = seat,
                        Label = TriageStrings.LabelHijacker(zh),
                        TimerText = "!",
                        AccentColor = ColCritical
                    });
                    continue;
                }

                if (p.SmkState > 0 || (p.Flags & PaxFlags.Smoking) != 0)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.High,
                        UrgencyScore = 790f,
                        Badge = seat,
                        Label = TriageStrings.LabelSmoking(zh),
                        TimerText = "!",
                        AccentColor = ColHigh
                    });
                }

                if (p.State == PaxState.Raging || p.State == PaxState.ActingUp || p.State == PaxState.Karate)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.High,
                        UrgencyScore = 770f,
                        Badge = seat,
                        Label = TriageStrings.LabelRaging(zh),
                        TimerText = "!",
                        AccentColor = ColHigh
                    });
                }
                else if (p.State == PaxState.Brat)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.High,
                        UrgencyScore = 720f,
                        Badge = seat,
                        Label = TriageStrings.LabelBrat(zh),
                        TimerText = "!",
                        AccentColor = ColHigh
                    });
                }
                else if (p.IsDrunk && !p.DrunkTaped && p.State == PaxState.Drunk)
                {
                    results.Add(new TriageItem
                    {
                        Severity = TriageSeverity.High,
                        UrgencyScore = 690f,
                        Badge = seat,
                        Label = TriageStrings.LabelDrunk(zh),
                        TimerText = "!",
                        AccentColor = ColHigh
                    });
                }
                else if (p.State == PaxState.Panicking)
                {
                    int panicPct = Mathf.Clamp(Mathf.RoundToInt(p.Panic / 2.55f), 1, 100);
                    results.Add(new TriageItem
                    {
                        Severity = panicPct >= 80 ? TriageSeverity.High : TriageSeverity.Medium,
                        UrgencyScore = 600f + panicPct,
                        Badge = seat,
                        Label = TriageStrings.LabelPanicking(zh),
                        TimerText = $"{panicPct}%",
                        AccentColor = panicPct >= 80 ? ColHigh : ColMedium
                    });
                }

                // 2. Service Requests (food, drinks, blanket, toy, toilet, calm)
                if (p.Request != RequestType.None)
                {
                    float leftSec = -1f;
                    if (p.RequestDeadline > 0.0)
                    {
                        leftSec = (float)(p.RequestDeadline - netNow);
                    }
                    else if (p.RequestPatience > 0f)
                    {
                        leftSec = p.RequestLeft01 * p.RequestPatience;
                    }

                    bool overdue = (p.Flags & PaxFlags.Overdue) != 0 || (leftSec >= 0f && leftSec <= 5f);
                    bool urgent = leftSec >= 0f && leftSec <= 15f;

                    TriageSeverity sev;
                    Color col;
                    if (overdue)
                    {
                        sev = TriageSeverity.Critical;
                        col = ColCritical;
                    }
                    else if (urgent)
                    {
                        sev = TriageSeverity.High;
                        col = ColHigh;
                    }
                    else
                    {
                        sev = TriageSeverity.Medium;
                        col = ColMedium;
                    }

                    string timerText = leftSec >= 0f
                        ? $"{Mathf.Max(0, Mathf.CeilToInt(leftSec))}s"
                        : $"{Mathf.Clamp(Mathf.RoundToInt(p.RequestLeft01 * 100f), 0, 100)}%";

                    float score = leftSec >= 0f
                        ? 500f - Mathf.Clamp(leftSec, 0f, 300f)
                        : 500f - p.RequestLeft01 * 100f;

                    results.Add(new TriageItem
                    {
                        Severity = sev,
                        UrgencyScore = score,
                        Badge = seat,
                        Label = TriageStrings.RequestName(zh, p.Request),
                        TimerText = timerText,
                        AccentColor = col
                    });
                }
            }
        }

        private void CollectMess(bool zh, List<TriageItem> results)
        {
            var messes = Mess.All;
            if (messes == null || messes.Count == 0) return;

            int vomit = 0;
            int toilet = 0;
            int other = 0;

            for (int i = 0; i < messes.Count; i++)
            {
                var m = messes[i];
                if (m == null || !m.Alive || !m.InWorld) continue;

                if (m.Kind == MessKind.Vomit) vomit++;
                else if (m.Kind == MessKind.Toilet) toilet++;
                else other++;
            }

            int total = vomit + toilet + other;
            if (total == 0) return;

            bool high = toilet > 0 || vomit >= 2;
            bool medium = vomit > 0 || total >= 3;
            results.Add(new TriageItem
            {
                Severity = high ? TriageSeverity.High : (medium ? TriageSeverity.Medium : TriageSeverity.Low),
                UrgencyScore = 250f + toilet * 50f + vomit * 30f + other * 5f,
                Badge = TriageStrings.BadgeMess(zh),
                Label = TriageStrings.MessSummary(zh, vomit, toilet, other),
                TimerText = $"x{total}",
                AccentColor = high ? ColHigh : (medium ? ColMedium : ColLow)
            });
        }

        private static string FormatSeat(Passenger p, bool zh)
        {
            int idx = p.SeatIndex;
            if (idx >= 0 && idx < 32)
            {
                int row = (idx / 4) + 1;
                char col = (char)('A' + (idx % 4));
                return $"{row}{col}";
            }

            if (p.RowNumber > 0)
                return $"R{p.RowNumber}";

            return TriageStrings.BadgePax(zh);
        }
    }
}
