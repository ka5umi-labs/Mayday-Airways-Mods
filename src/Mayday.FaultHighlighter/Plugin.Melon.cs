#if MELONLOADER
using Mayday.Mods.Common;
using MelonLoader;

[assembly: MelonInfo(typeof(Mayday.FaultHighlighter.FaultHighlighterMelonMod), Mayday.FaultHighlighter.ModInfo.Name, Mayday.FaultHighlighter.ModInfo.Version, Mayday.FaultHighlighter.ModInfo.Author)]
[assembly: MelonGame(Mayday.FaultHighlighter.ModInfo.GameDeveloper, Mayday.FaultHighlighter.ModInfo.GameName)]

namespace Mayday.FaultHighlighter
{
    public sealed class FaultHighlighterMelonMod : MelonMod
    {
        private FaultEspController _controller;

        public override void OnInitializeMelon()
        {
            var logger = new MelonLogAdapter(LoggerInstance);
            var config = new MelonModConfig("FaultHighlighter");
            _controller = new FaultEspController(logger, config);
            _controller.Initialize();
        }

        public override void OnLateUpdate()
        {
            _controller?.LateUpdate();
        }

        public override void OnDeinitializeMelon()
        {
            _controller?.Dispose();
            _controller = null;
        }
    }
}
#endif
