using Mayday.Mods.Common;

namespace Mayday.FaultHighlighter
{
    internal sealed class FaultConfig
    {
        public ConfigValue<bool> Enabled { get; }
        public ConfigValue<string> ToggleKey { get; }
        public ConfigValue<string> CriticalOnlyKey { get; }
        public ConfigValue<bool> CriticalOnly { get; }
        public ConfigValue<string> Language { get; }

        public ConfigValue<bool> ShowOffscreenArrows { get; }
        public ConfigValue<bool> ShowDistance { get; }
        public ConfigValue<float> MarkerScale { get; }
        public ConfigValue<float> MaxDistance { get; }
        public ConfigValue<float> NearFadeDistance { get; }
        public ConfigValue<int> MaxMarkers { get; }
        public ConfigValue<bool> ShowOnGround { get; }

        public ConfigValue<bool> ShowFires { get; }
        public ConfigValue<bool> ShowEngines { get; }
        public ConfigValue<bool> ShowDoors { get; }
        public ConfigValue<bool> ShowHull { get; }
        public ConfigValue<bool> ShowFuel { get; }
        public ConfigValue<bool> ShowGear { get; }
        public ConfigValue<bool> ShowElectrical { get; }
        public ConfigValue<bool> ShowCabinFaults { get; }

        public FaultConfig(IModConfig cfg)
        {
            Enabled = cfg.Bind("General", "Enabled", true, "Enable or disable 3D fault markers.");
            ToggleKey = cfg.Bind("General", "ToggleKey", "F5", "Key to toggle Fault Highlighter on/off (Unity InputSystem Key name, e.g. F5).");
            CriticalOnlyKey = cfg.Bind("General", "CriticalOnlyKey", "None", "Optional key to toggle Critical-Only filter (e.g. F4, or None to disable).");
            CriticalOnly = cfg.Bind("General", "CriticalOnly", false, "When true, only show Critical emergencies (fires, loose doors, hull breaches, bombs).");
            Language = cfg.Bind("General", "Language", "Auto", "Display language: Auto (follows game), EN, or ZH.");

            ShowOffscreenArrows = cfg.Bind("Display", "ShowOffscreenArrows", true, "Show directional pointers at screen edges for faults behind or outside camera view.");
            ShowDistance = cfg.Bind("Display", "ShowDistance", true, "Show distance in meters to each fault.");
            MarkerScale = cfg.Bind("Display", "MarkerScale", 1.0f, "Marker scale multiplier (0.7 - 1.5).");
            MaxDistance = cfg.Bind("Display", "MaxDistance", 80f, "Maximum distance (meters) to render fault markers.");
            NearFadeDistance = cfg.Bind("Display", "NearFadeDistance", 1.8f, "Gently fade markers closer than this distance so they never obstruct repair aiming.");
            MaxMarkers = cfg.Bind("Display", "MaxMarkers", 16, "Maximum simultaneous markers shown (4 - 24).");
            ShowOnGround = cfg.Bind("Display", "ShowOnGround", true, "Also highlight aircraft faults while on the ground.");

            ShowFires = cfg.Bind("Filters", "ShowFires", true, "Highlight active FireNodes.");
            ShowEngines = cfg.Bind("Filters", "ShowEngines", true, "Highlight engine fires, overheat, oil leaks, open/missing cowls, dead plugs/battery.");
            ShowDoors = cfg.Bind("Filters", "ShowDoors", true, "Highlight loose doors (with countdown), jammed doors, and bombs.");
            ShowHull = cfg.Bind("Filters", "ShowHull", true, "Highlight hull breaches, open wall sections, and wing splits.");
            ShowFuel = cfg.Bind("Filters", "ShowFuel", true, "Highlight open fuel tank caps (in flight) and fuel leaks.");
            ShowGear = cfg.Bind("Filters", "ShowGear", true, "Highlight jammed landing gear legs and damaged wheels.");
            ShowElectrical = cfg.Bind("Filters", "ShowElectrical", true, "Highlight tripped electrical panel, missing parts, autopilot module faults, and broken nav screen.");
            ShowCabinFaults = cfg.Bind("Filters", "ShowCabinFaults", true, "Highlight clogged toilet and overheating/broken galley appliances.");
        }
    }
}
