using System;
using UnityEngine;

namespace Mayday.FaultHighlighter
{
    internal enum FaultSeverity
    {
        Critical = 0, // Fire, loose door, hull breach, wing split, door bomb
        High = 1,     // Gear jam, fuel leak/open cap in flight, engine overheat/oil leak, elec fire/trip, AP fault
        Medium = 2    // Open/loose cowl, dead plugs/battery, wheel damage, nav screen, clogged toilet, broken galley
    }

    internal struct FaultTarget : IComparable<FaultTarget>
    {
        public FaultSeverity Severity;
        public Vector3 WorldPos;
        public string Tag;      // Short badge e.g. "FIRE", "ENG1", "DOOR"
        public string Title;    // Concise description e.g. "Loose Door (2s)"
        public Color Color;
        public float Distance;  // Filled before sorting

        public int CompareTo(FaultTarget other)
        {
            int sevCmp = ((int)Severity).CompareTo((int)other.Severity);
            if (sevCmp != 0)
                return sevCmp;

            return Distance.CompareTo(other.Distance);
        }
    }
}
