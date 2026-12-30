using ServeAsSoldier.Diagnostics;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ServeAsSoldier.UI;

// On-screen panel of an arena training mission (SaSTrainingHud: CustomArenaBattleMissionController; SaSRecruitTrainingHud: CustomArenaTrainingMissionController),
// owned by its controller; always Close() it when the mission ends.
internal class TrainingHudLayer<TVm> where TVm : ViewModel
{
    private readonly ScreenBase _screen;
    private readonly GauntletLayer _layer;
    private readonly GauntletMovieIdentifier _movie;

    internal TVm Vm { get; }

    private TrainingHudLayer(ScreenBase screen, string movieName, TVm vm)
    {
        _screen = screen;
        Vm = vm;
        // No input restrictions: display only, never takes mouse or keys.
        _layer = new GauntletLayer(movieName, SubModule.Balance.UiTrainingHudLayerOrder, false);
        _movie = _layer.LoadMovie(movieName, vm);
        screen.AddLayer(_layer);
    }

    // Null when no screen is up (logged); the view model is finalized then.
    internal static TrainingHudLayer<TVm>? Open(string movieName, TVm vm)
    {
        if (ScreenManager.TopScreen is not { } screen)
        {
            SaSLogger.Warn($"TrainingHud: no top screen, {movieName} not shown");
            vm.OnFinalize();
            return null;
        }
        SaSLogger.Debug($"TrainingHud: {movieName} open on {screen.GetType().Name}");
        return new TrainingHudLayer<TVm>(screen, movieName, vm);
    }

    internal void Close()
    {
        _layer.ReleaseMovie(_movie);
        _screen.RemoveLayer(_layer);
        Vm.OnFinalize();
    }
}
