#if BEPINEX
using BepInEx;
using Mayday.Mods.Common;

namespace Mayday.CabinTriageHUD
{
    [BepInPlugin(ModInfo.Guid, ModInfo.Name, ModInfo.Version)]
    public sealed class CabinTriageBepInExPlugin : BaseUnityPlugin
    {
        private TriageHudController _controller;

        private void Awake()
        {
            var logger = new BepInExLogAdapter(Logger);
            var config = new BepInExModConfig(Config);
            _controller = new TriageHudController(logger, config);
            _controller.Initialize();
        }

        private void Update()
        {
            _controller?.Update();
        }

        private void OnDestroy()
        {
            _controller?.Dispose();
            _controller = null;
        }
    }
}
#endif
