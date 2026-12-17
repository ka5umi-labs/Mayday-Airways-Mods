using System;
using UnityEngine;

namespace Mayday.CabinTriageHUD
{
    internal enum TriageSeverity
    {
        Critical = 0, // Active fire, loose door, hull breach, oven rumble/overheat, hijacker, overdue panic
        High = 1,     // Toilet clog, passenger request <15s, oven fire warning, overload, unruly/smoking pax
        Medium = 2,   // Normal passenger request, cooking/brewing, broken galley machine, vomit/toilet mess
        Low = 3       // Minor spill/trash, empty cups/capsules, broken lav light
    }

    internal struct TriageItem : IComparable<TriageItem>
    {
        public TriageSeverity Severity;
        public float UrgencyScore; // Higher = shown higher within same severity
        public string Badge;       // e.g. "FIRE", "3A", "OVEN", "LAV"
        public string Label;       // e.g. "Burger", "Clogged", "Loose Door"
        public string TimerText;   // e.g. "6s", "~45s", "32%"
        public Color AccentColor;

        public int CompareTo(TriageItem other)
        {
            int sevCmp = ((int)Severity).CompareTo((int)other.Severity);
            if (sevCmp != 0)
                return sevCmp;

            int scoreCmp = other.UrgencyScore.CompareTo(UrgencyScore);
            if (scoreCmp != 0)
                return scoreCmp;

            return string.CompareOrdinal(Badge, other.Badge);
        }
    }
}
