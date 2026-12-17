using System;

namespace Mayday.Mods.Common
{
    public interface IModLogger
    {
        void Info(string message);
        void Warn(string message);
        void Error(string message);
    }

#if BEPINEX
    public sealed class BepInExLogAdapter : IModLogger
    {
        private readonly BepInEx.Logging.ManualLogSource _log;

        public BepInExLogAdapter(BepInEx.Logging.ManualLogSource log)
        {
            _log = log;
        }

        public void Info(string message) => _log?.LogInfo(message);
        public void Warn(string message) => _log?.LogWarning(message);
        public void Error(string message) => _log?.LogError(message);
    }
#endif

#if MELONLOADER
    public sealed class MelonLogAdapter : IModLogger
    {
        private readonly MelonLoader.MelonLogger.Instance _log;

        public MelonLogAdapter(MelonLoader.MelonLogger.Instance log)
        {
            _log = log;
        }

        public void Info(string message) => _log?.Msg(message);
        public void Warn(string message) => _log?.Warning(message);
        public void Error(string message) => _log?.Error(message);
    }
#endif
}
