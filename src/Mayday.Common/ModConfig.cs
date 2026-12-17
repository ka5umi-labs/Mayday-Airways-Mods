using System;
using System.Collections.Generic;

namespace Mayday.Mods.Common
{
    public sealed class ConfigValue<T>
    {
        private readonly Func<T> _getter;
        private readonly Action<T> _setter;

        public ConfigValue(Func<T> getter, Action<T> setter)
        {
            _getter = getter;
            _setter = setter;
        }

        public T Value
        {
            get => _getter();
            set => _setter(value);
        }
    }

    public interface IModConfig
    {
        ConfigValue<T> Bind<T>(string section, string key, T defaultValue, string description);
        void Save();
    }

#if BEPINEX
    public sealed class BepInExModConfig : IModConfig
    {
        private readonly BepInEx.Configuration.ConfigFile _config;

        public BepInExModConfig(BepInEx.Configuration.ConfigFile config)
        {
            _config = config;
        }

        public ConfigValue<T> Bind<T>(string section, string key, T defaultValue, string description)
        {
            var entry = _config.Bind(section, key, defaultValue, description);
            return new ConfigValue<T>(() => entry.Value, v => entry.Value = v);
        }

        public void Save()
        {
            _config.Save();
        }
    }
#endif

#if MELONLOADER
    public sealed class MelonModConfig : IModConfig
    {
        private readonly string _prefix;
        private readonly Dictionary<string, MelonLoader.MelonPreferences_Category> _categories =
            new Dictionary<string, MelonLoader.MelonPreferences_Category>(StringComparer.OrdinalIgnoreCase);

        public MelonModConfig(string modId)
        {
            _prefix = modId;
        }

        public ConfigValue<T> Bind<T>(string section, string key, T defaultValue, string description)
        {
            string catId = string.IsNullOrEmpty(section) ? _prefix : _prefix + "_" + section;
            if (!_categories.TryGetValue(catId, out var cat))
            {
                cat = MelonLoader.MelonPreferences.CreateCategory(catId, _prefix + " - " + section);
                _categories[catId] = cat;
            }

            var entry = cat.CreateEntry(key, defaultValue, key, description, false, false, null);
            return new ConfigValue<T>(() => entry.Value, v => entry.Value = v);
        }

        public void Save()
        {
            MelonLoader.MelonPreferences.Save();
        }
    }
#endif
}
