#if BEPINEX
using BepInEx;
using Mayday.Mods.Common;

namespace Mayday.FaultHighlighter
{
    [BepInPlugin(ModInfo.Guid, ModInfo.Name, ModInfo.Version)]
    public sealed class FaultHighlighterBepInExPlugin : BaseUnityPlugin
    {
        private FaultEspController _controller;

        private void Awake()
        {
            var logger = new BepInExLogAdapter(Logger);
            var config = new BepInExModConfig(Config);
            _controller = new FaultEspController(logger, config);
            _controller.Initialize();
        }

        private void LateUpdate()
        {
            _controller?.LateUpdate();
        }

        private void OnDestroy()
        {
            _controller?.Dispose();
            _controller = null;
        }
    }
}
#endif
