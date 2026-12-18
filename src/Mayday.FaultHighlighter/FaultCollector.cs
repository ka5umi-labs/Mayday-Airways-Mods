using System.Collections.Generic;
using Mayday.Flight;
using Mayday.Service;
using Mayday.Systems;
using UnityEngine;

namespace Mayday.FaultHighlighter
{
    internal sealed class FaultCollector
    {
        private static readonly Color ColCritical = new Color(0.98f, 0.24f, 0.22f, 1f);
        private static readonly Color ColHigh = new Color(0.99f, 0.60f, 0.14f, 1f);
        private static readonly Color ColMedium = new Color(0.28f, 0.80f, 0.98f, 1f);

        private static readonly DoorId[] AllDoors =
        {
            DoorId.Main, DoorId.Cargo, DoorId.HatchL, DoorId.HatchR,
            DoorId.Cockpit, DoorId.CargoInner, DoorId.Ramp
        };

        private readonly List<string> _partsBuf = new List<string>(6);

        public void Collect(FaultConfig cfg, bool zh, bool inFlight, Vector3 camPos, List<FaultTarget> results)
        {
            results.Clear();

            if (cfg.ShowFires.Value)
                CollectFires(zh, results);

            if (cfg.ShowEngines.Value)
                CollectEngines(zh, results);

            if (cfg.ShowDoors.Value)
                CollectDoors(zh, results);

            if (cfg.ShowHull.Value)
                CollectHull(zh, results);

            if (cfg.ShowFuel.Value)
                CollectFuel(zh, inFlight, results);

            if (cfg.ShowGear.Value)
                CollectGear(zh, results);

            if (cfg.ShowElectrical.Value)
                CollectElectrical(zh, results);

            if (cfg.ShowCabinFaults.Value)
                CollectCabinFaults(zh, results);

            float maxDist = Mathf.Max(5f, cfg.MaxDistance.Value);
            bool criticalOnly = cfg.CriticalOnly.Value;

            for (int i = results.Count - 1; i >= 0; i--)
            {
                var item = results[i];
                if (criticalOnly && item.Severity != FaultSeverity.Critical)
                {
                    results.RemoveAt(i);
                    continue;
                }

                float d = Vector3.Distance(camPos, item.WorldPos);
                if (d > maxDist || float.IsNaN(d))
                {
                    results.RemoveAt(i);
                    continue;
                }

                item.Distance = d;
                results[i] = item;
            }

            results.Sort();
        }

        private void CollectFires(bool zh, List<FaultTarget> results)
        {
            var fires = FireNode.All;
            if (fires == null) return;

            for (int i = 0; i < fires.Count; i++)
            {
                var f = fires[i];
                if (f == null || f.Intensity <= 0.01f) continue;

                Vector3 pos = f.SprayPoint.sqrMagnitude > 0.001f ? f.SprayPoint : f.transform.position;
                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Critical,
                    WorldPos = pos,
                    Tag = FaultStrings.TagFire(zh),
                    Title = FaultStrings.FireLabel(zh, f.SourceTag),
                    Color = ColCritical
                });
            }
        }

        private void CollectEngines(bool zh, List<FaultTarget> results)
        {
            var engines = SysRefs.Engines;
            if (engines == null) return;

            for (int i = 0; i < engines.Length; i++)
            {
                var eng = engines[i];
                if (eng == null) continue;

                _partsBuf.Clear();
                FaultSeverity sev = FaultSeverity.Medium;
                bool hasAny = false;
                Vector3 pos = eng.HubPos.sqrMagnitude > 0.001f ? eng.HubPos : eng.transform.position;

                ushort bits = eng.Faults;
                bool onFire = eng.OnFire || eng.FireIntensity > 0.05f || (bits & (ushort)EngineFault.Fire) != 0;
                if (onFire)
                {
                    hasAny = true;
                    sev = FaultSeverity.Critical;
                    _partsBuf.Add(FaultStrings.EngineFire(zh));
                    if (eng.FirePos.sqrMagnitude > 0.001f) pos = eng.FirePos;
                }

                if ((bits & (ushort)EngineFault.Overheat) != 0 || eng.CoolingFault)
                {
                    hasAny = true;
                    if (sev > FaultSeverity.High) sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineOverheat(zh));
                }

                if (eng.OilLeaking || (bits & (ushort)EngineFault.OilLeak) != 0)
                {
                    hasAny = true;
                    if (sev > FaultSeverity.High) sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineOilLeak(zh));
                }
                else if (EngineUnit.OilLive && eng.OilLow)
                {
                    hasAny = true;
                    if (sev > FaultSeverity.High) sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineLowOil(zh));
                }

                if (eng.NeedsKit)
                {
                    hasAny = true;
                    if (sev > FaultSeverity.High) sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineNeedsKit(zh));
                }

                if (eng.Cowl == CowlState.Loose || eng.Cowl == CowlState.Missing || eng.Cowl == CowlState.Open)
                {
                    hasAny = true;
                    if (eng.Cowl != CowlState.Open && sev > FaultSeverity.High) sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineCowl(zh, eng.Cowl));
                }

                if (eng.PlugsPlay && eng.PlugsDead > 0)
                {
                    hasAny = true;
                    _partsBuf.Add(FaultStrings.EnginePlugs(zh, eng.PlugsDead));
                }

                if (EngineUnit.BatteryLive && (!eng.BatteryIn || eng.Battery01 < 0.15f))
                {
                    hasAny = true;
                    _partsBuf.Add(FaultStrings.EngineBattery(zh, !eng.BatteryIn));
                }

                // Catch any remaining EngineFault flags (Prop, Intake, Swallow, Hit, BirdBurn, etc.)
                if (!hasAny && bits != 0)
                {
                    hasAny = true;
                    sev = FaultSeverity.High;
                    _partsBuf.Add(FaultStrings.EngineFaultGeneric(zh));
                }

                if (!hasAny) continue;

                string summary = _partsBuf.Count <= 2
                    ? string.Join(" / ", _partsBuf)
                    : $"{_partsBuf[0]} / {_partsBuf[1]} (+{_partsBuf.Count - 2})";

                results.Add(new FaultTarget
                {
                    Severity = sev,
                    WorldPos = pos,
                    Tag = FaultStrings.TagEngine(zh, i + 1),
                    Title = summary,
                    Color = ColorFor(sev)
                });
            }
        }

        private void CollectDoors(bool zh, List<FaultTarget> results)
        {
            var doors = SysRefs.Doors;
            if (doors == null) return;

            for (int i = 0; i < AllDoors.Length; i++)
            {
                DoorId d = AllDoors[i];
                bool loose = doors.IsLoose(d);
                bool bomb = doors.HasBomb(d);
                bool jammed = doors.IsJammed(d);

                if (!loose && !bomb && !jammed) continue;

                Vector3 pos = doors.DoorPos(d);
                if (pos.sqrMagnitude < 0.001f) pos = doors.transform.position;

                if (bomb)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.Critical,
                        WorldPos = pos,
                        Tag = FaultStrings.TagDoor(zh),
                        Title = FaultStrings.DoorBomb(zh, d),
                        Color = ColCritical
                    });
                }
                else if (loose)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.Critical,
                        WorldPos = pos,
                        Tag = FaultStrings.TagDoor(zh),
                        Title = FaultStrings.DoorLoose(zh, d, Mathf.Max(0, doors.LooseSecondsLeft)),
                        Color = ColCritical
                    });
                }
                else if (jammed)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.High,
                        WorldPos = pos,
                        Tag = FaultStrings.TagDoor(zh),
                        Title = FaultStrings.DoorJammed(zh, d),
                        Color = ColHigh
                    });
                }
            }
        }

        private void CollectHull(bool zh, List<FaultTarget> results)
        {
            var hull = SysRefs.Hull;
            if (hull == null) return;

            // Panel breaches
            int panelCount = HullSystem.PanelNames != null ? HullSystem.PanelNames.Length : 12;
            for (int i = 0; i < panelCount; i++)
            {
                if (!hull.Breached(i)) continue;

                Vector3 pos = hull.BreachPos(i);
                if (pos.sqrMagnitude < 0.001f) pos = HullSystem.PanelCenter(i);

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Critical,
                    WorldPos = pos,
                    Tag = FaultStrings.TagHull(zh),
                    Title = FaultStrings.HullBreach(zh),
                    Color = ColCritical
                });
            }

            // Open / leaking wall sections
            int secCount = HullSystem.SectionNames != null ? HullSystem.SectionNames.Length : 0;
            for (int s = 0; s < secCount; s++)
            {
                if (!hull.SectionOpen(s) && !hull.SectionLeaking(s)) continue;

                Vector3 pos = hull.SectionCenter(s);
                if (pos.sqrMagnitude < 0.001f) continue;

                // Avoid stacking right on top of a panel breach already added within 0.8m
                if (HasNearbyTarget(results, pos, 0.8f)) continue;

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Critical,
                    WorldPos = pos,
                    Tag = FaultStrings.TagHull(zh),
                    Title = FaultStrings.HullSection(zh),
                    Color = ColCritical
                });
            }

            // Wing splits (0 = Left, 1 = Right)
            for (int side = 0; side < 2; side++)
            {
                if (!hull.WingSplitOpen(side)) continue;

                Vector3 pos = hull.WingSplitSpot(side);
                if (pos.sqrMagnitude < 0.001f) continue;

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Critical,
                    WorldPos = pos,
                    Tag = FaultStrings.TagWing(zh),
                    Title = FaultStrings.WingSplit(zh, side),
                    Color = ColCritical
                });
            }
        }

        private void CollectFuel(bool zh, bool inFlight, List<FaultTarget> results)
        {
            var fuel = SysRefs.Fuel;
            if (fuel != null && fuel.leakPoints != null)
            {
                for (int i = 0; i < fuel.leakPoints.Length; i++)
                {
                    if (!fuel.Leaking(i)) continue;
                    var lp = fuel.leakPoints[i];
                    if (lp == null) continue;

                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.High,
                        WorldPos = lp.position,
                        Tag = FaultStrings.TagFuel(zh),
                        Title = FaultStrings.FuelLeak(zh),
                        Color = ColHigh
                    });
                }
            }

            // Highlight open fuel caps during Flight (on ground players open caps intentionally to refuel)
            if (!inFlight) return;

            var inlets = FuelInlet.All;
            if (inlets != null)
            {
                for (int i = 0; i < inlets.Count; i++)
                {
                    var inlet = inlets[i];
                    if (inlet == null || !inlet.IsOpen) continue;

                    Vector3 pos = inlet.MouthPoint.sqrMagnitude > 0.001f
                        ? inlet.MouthPoint
                        : (inlet.InteractTransform != null ? inlet.InteractTransform.position : inlet.transform.position);

                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.High,
                        WorldPos = pos,
                        Tag = FaultStrings.TagFuel(zh),
                        Title = FaultStrings.FuelCapOpen(zh, inlet.IsMain),
                        Color = ColHigh
                    });
                }
            }
        }

        private void CollectGear(bool zh, List<FaultTarget> results)
        {
            var flight = PlaneFlight.Instance;
            if (flight == null) return;

            int jammedWheel = flight.GearJammed ? flight.JammedWheel : -1;
            if (flight.GearJammed && jammedWheel >= 0)
            {
                Vector3 pos = flight.GearLegFixPoint(jammedWheel);
                if (pos.sqrMagnitude < 0.001f) pos = PlaneFlight.WheelPos(jammedWheel);

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.High,
                    WorldPos = pos,
                    Tag = FaultStrings.TagGear(zh),
                    Title = FaultStrings.GearJammed(zh, jammedWheel),
                    Color = ColHigh
                });
            }

            for (int w = 0; w < 3; w++)
            {
                if (w == jammedWheel) continue;
                if (!flight.WheelDamaged(w)) continue;

                Vector3 pos = PlaneFlight.WheelPos(w);
                if (pos.sqrMagnitude < 0.001f) continue;

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Medium,
                    WorldPos = pos,
                    Tag = FaultStrings.TagWheel(zh),
                    Title = FaultStrings.WheelDamaged(zh, w),
                    Color = ColMedium
                });
            }
        }

        private void CollectElectrical(bool zh, List<FaultTarget> results)
        {
            var elec = SysRefs.Elec;
            if (elec != null)
            {
                Vector3 panelPos = elec.PanelPos.sqrMagnitude > 0.001f
                    ? elec.PanelPos
                    : (elec.panel != null ? elec.panel.position : elec.transform.position);

                if (elec.BlazeBurning)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.Critical,
                        WorldPos = panelPos,
                        Tag = FaultStrings.TagElec(zh),
                        Title = FaultStrings.ElecBlaze(zh),
                        Color = ColCritical
                    });
                }
                else if (elec.PanelTripBits != 0 || elec.PartsOutBits != 0 || elec.ActiveCount > 0)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.High,
                        WorldPos = panelPos,
                        Tag = FaultStrings.TagElec(zh),
                        Title = FaultStrings.ElecTripped(zh, elec.ActiveCount),
                        Color = ColHigh
                    });
                }
                else if (ElectricalSystem.PanelPlays && !elec.PanelBatteryOk)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = FaultSeverity.Medium,
                        WorldPos = panelPos,
                        Tag = FaultStrings.TagElec(zh),
                        Title = FaultStrings.ElecBattery(zh),
                        Color = ColMedium
                    });
                }

                // Autopilot module fault
                if (elec.ApBlazeBurning || elec.ApModuleBurnt || elec.ApModuleNeedsCrew || elec.ApFuseBlown || elec.ApAnyPlugDead)
                {
                    Vector3 apPos = elec.apMachine != null ? elec.apMachine.transform.position : panelPos;
                    bool critical = elec.ApBlazeBurning;
                    results.Add(new FaultTarget
                    {
                        Severity = critical ? FaultSeverity.Critical : FaultSeverity.High,
                        WorldPos = apPos,
                        Tag = FaultStrings.TagAp(zh),
                        Title = FaultStrings.ApFault(zh),
                        Color = critical ? ColCritical : ColHigh
                    });
                }
            }

            // Nav screen broken
            var nav = NavScreenFault.Instance;
            if (nav != null && nav.Broken)
            {
                Vector3 pos = nav.RepairFocus.sqrMagnitude > 0.001f
                    ? nav.RepairFocus
                    : (nav.InteractTransform != null ? nav.InteractTransform.position : nav.transform.position);

                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Medium,
                    WorldPos = pos,
                    Tag = FaultStrings.TagNav(zh),
                    Title = FaultStrings.NavBroken(zh),
                    Color = ColMedium
                });
            }
        }

        private void CollectCabinFaults(bool zh, List<FaultTarget> results)
        {
            var lav = LavSystem.Instance;
            if (lav != null && (lav.IsClogged || lav.Clog > 0))
            {
                Vector3 pos = lav.BowlPoint.sqrMagnitude > 0.001f ? lav.BowlPoint : lav.transform.position;
                results.Add(new FaultTarget
                {
                    Severity = FaultSeverity.Medium,
                    WorldPos = pos,
                    Tag = FaultStrings.TagLav(zh),
                    Title = FaultStrings.LavClogged(zh),
                    Color = ColMedium
                });
            }

            var galley = GalleySystem.Instance;
            if (galley != null)
            {
                bool fireWarn = galley.FireWarn != 0;
                bool broken = galley.Overloading || galley.Oven.jammed || galley.Oven.blasted ||
                              galley.BrkOven > 0 || galley.BrkHotWater > 0 || galley.BrkCoffee > 0 || galley.BrkOutlet > 0;
                if (fireWarn || broken)
                {
                    results.Add(new FaultTarget
                    {
                        Severity = fireWarn ? FaultSeverity.Critical : FaultSeverity.Medium,
                        WorldPos = galley.transform.position + Vector3.up * 1.1f,
                        Tag = FaultStrings.TagGalley(zh),
                        Title = FaultStrings.GalleyAlert(zh, fireWarn),
                        Color = fireWarn ? ColCritical : ColMedium
                    });
                }
            }
        }

        private static bool HasNearbyTarget(List<FaultTarget> list, Vector3 pos, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < list.Count; i++)
            {
                if ((list[i].WorldPos - pos).sqrMagnitude <= r2)
                    return true;
            }
            return false;
        }

        private static Color ColorFor(FaultSeverity sev)
        {
            switch (sev)
            {
                case FaultSeverity.Critical: return ColCritical;
                case FaultSeverity.High: return ColHigh;
                default: return ColMedium;
            }
        }
    }
}
