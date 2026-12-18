using Mayday.Mods.Common;

namespace Mayday.CabinTriageHUD
{
    internal sealed class TriageConfig
    {
        public ConfigValue<bool> Enabled { get; }
        public ConfigValue<bool> StartCollapsed { get; }
        public ConfigValue<string> ToggleHudKey { get; }
        public ConfigValue<string> CollapseKey { get; }
        public ConfigValue<string> Language { get; }

        public ConfigValue<string> Anchor { get; }
        public ConfigValue<float> OffsetX { get; }
        public ConfigValue<float> OffsetY { get; }
        public ConfigValue<float> Scale { get; }
        public ConfigValue<float> BackgroundAlpha { get; }
        public ConfigValue<int> MaxVisibleItems { get; }
        public ConfigValue<bool> HideWhenEmpty { get; }
        public ConfigValue<bool> ShowOnGround { get; }

        public ConfigValue<bool> ShowEmergencies { get; }
        public ConfigValue<bool> ShowGalley { get; }
        public ConfigValue<bool> ShowLavatory { get; }
        public ConfigValue<bool> ShowPassengers { get; }
        public ConfigValue<bool> ShowMess { get; }

        public TriageConfig(IModConfig cfg)
        {
            Enabled = cfg.Bind("General", "Enabled", true, "Show or hide the Cabin Triage HUD.");
            StartCollapsed = cfg.Bind("General", "StartCollapsed", false, "Start in compact collapsed badge mode.");
            ToggleHudKey = cfg.Bind("General", "ToggleHudKey", "F6", "Key to toggle HUD visibility (Unity InputSystem Key name, e.g. F6).");
            CollapseKey = cfg.Bind("General", "CollapseKey", "F11", "Key to toggle collapsed/expanded mode (default F11 to avoid built-in F7 flight debug overlay).");
            Language = cfg.Bind("General", "Language", "Auto", "HUD language: Auto (follows game), EN, or ZH.");

            Anchor = cfg.Bind("Layout", "Anchor", "TopRight", "Corner anchor: TopRight, TopLeft, BottomRight, BottomLeft.");
            OffsetX = cfg.Bind("Layout", "OffsetX", 24f, "Horizontal margin from anchored screen edge (1080p ref pixels).");
            OffsetY = cfg.Bind("Layout", "OffsetY", 24f, "Vertical margin from anchored screen edge (1080p ref pixels).");
            Scale = cfg.Bind("Layout", "Scale", 1.0f, "HUD scale multiplier (0.7 - 1.5).");
            BackgroundAlpha = cfg.Bind("Layout", "BackgroundAlpha", 0.78f, "Panel background opacity (0.2 - 1.0).");
            MaxVisibleItems = cfg.Bind("Layout", "MaxVisibleItems", 10, "Maximum number of triage rows shown when expanded (3 - 20).");
            HideWhenEmpty = cfg.Bind("Layout", "HideWhenEmpty", false, "Hide panel completely when there are no active tasks.");
            ShowOnGround = cfg.Bind("Layout", "ShowOnGround", true, "Also show HUD during Ground / Boarding phase.");

            ShowEmergencies = cfg.Bind("Filters", "ShowEmergencies", true, "Track fires, loose doors, hull breaches, depressurization, engine fires.");
            ShowGalley = cfg.Bind("Filters", "ShowGalley", true, "Track oven/coffee/hot-water timers, fire warnings, overloads, broken appliances, empty cups/capsules.");
            ShowLavatory = cfg.Bind("Filters", "ShowLavatory", true, "Track toilet clogs, filth/overflow risk, and broken lavatory light.");
            ShowPassengers = cfg.Bind("Filters", "ShowPassengers", true, "Track passenger service requests, panic, smoking, hijackers, and unruly passengers.");
            ShowMess = cfg.Bind("Filters", "ShowMess", true, "Track vomit, spills, and cabin messes.");
        }
    }
}
