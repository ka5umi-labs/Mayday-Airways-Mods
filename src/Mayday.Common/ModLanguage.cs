using System;

namespace Mayday.Mods.Common
{
    public static class ModLanguage
    {
        /// <summary>
        /// Returns true when the mod should display Simplified Chinese.
        /// Preference values: "Auto" (follows Mayday.Loc.Lang), "ZH", "EN".
        /// </summary>
        public static bool IsChinese(string preference)
        {
            if (!string.IsNullOrEmpty(preference))
            {
                if (preference.Equals("ZH", StringComparison.OrdinalIgnoreCase) ||
                    preference.Equals("CN", StringComparison.OrdinalIgnoreCase) ||
                    preference.Equals("schinese", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (preference.Equals("EN", StringComparison.OrdinalIgnoreCase) ||
                    preference.Equals("English", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            try
            {
                string gameLang = Mayday.Loc.Lang;
                if (!string.IsNullOrEmpty(gameLang) &&
                    gameLang.IndexOf("chinese", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            catch
            {
                // Ignore early initialization calls before Loc is ready.
            }

            return false;
        }
    }
}
