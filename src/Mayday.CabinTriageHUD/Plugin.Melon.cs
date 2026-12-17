#if MELONLOADER
using Mayday.Mods.Common;
using MelonLoader;

[assembly: MelonInfo(typeof(Mayday.CabinTriageHUD.CabinTriageMelonMod), Mayday.CabinTriageHUD.ModInfo.Name, Mayday.CabinTriageHUD.ModInfo.Version, Mayday.CabinTriageHUD.ModInfo.Author)]
[assembly: MelonGame(Mayday.CabinTriageHUD.ModInfo.GameDeveloper, Mayday.CabinTriageHUD.ModInfo.GameName)]

namespace Mayday.CabinTriageHUD
{
    public sealed class CabinTriageMelonMod : MelonMod
    {
        private TriageHudController _controller;

        public override void OnInitializeMelon()
        {
            var logger = new MelonLogAdapter(LoggerInstance);
            var config = new MelonModConfig("CabinTriageHUD");
            _controller = new TriageHudController(logger, config);
            _controller.Initialize();
        }

        public override void OnUpdate()
        {
            _controller?.Update();
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _controller?.OnSceneChanged();
        }

        public override void OnDeinitializeMelon()
        {
            _controller?.Dispose();
            _controller = null;
        }
    }
}
#endif
