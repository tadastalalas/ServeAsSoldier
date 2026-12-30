using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;

namespace ServeAsSoldier.UI;

// Static owner of the single gear-selection Gauntlet layer; always pair CreateVMLayer with DeleteVMLayer.
internal static class EquipmentSelectorLayer
{
    private static GauntletLayer? _layer;
    private static GauntletMovieIdentifier? _movie;
    private static SaSEquipmentSelectorVM? _vm;

    internal static void CreateVMLayer(List<ItemObject> list, string equipmentType, List<CharacterObject> selectedCharacters)
    {
        if (_layer != null)
        {
            SaSLogger.Warn($"EquipmentSelector: CreateVMLayer({equipmentType}) ignored, layer already open");
            return;
        }
        SaSLogger.Debug($"EquipmentSelector: open {equipmentType}, {list?.Count ?? 0} items, topScreen={ScreenManager.TopScreen?.GetType().Name}");

        // Build everything into locals; statics are assigned only after the layer is live
        // so an exception mid-way cannot leave a half-initialized, input-locking layer behind.
        GauntletLayer layer = new GauntletLayer("GauntletLayer", SubModule.Balance.UiLayerPriority, false);
        SaSEquipmentSelectorVM vm = new SaSEquipmentSelectorVM(list, equipmentType, selectedCharacters);
        GauntletMovieIdentifier movie = layer.LoadMovie("SaSEquipmentSelection", vm);
        layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
        layer.IsFocusLayer = true;
        ScreenManager.TopScreen.AddLayer(layer);
        ScreenManager.TrySetFocus(layer);

        _layer = layer;
        _movie = movie;
        _vm = vm;
        SaSLogger.Debug($"EquipmentSelector: layer added, order={SubModule.Balance.UiLayerPriority}");
    }

    internal static void DeleteVMLayer()
    {
        ScreenBase topScreen = ScreenManager.TopScreen;
        if (_layer != null)
        {
            _layer.InputRestrictions.ResetInputRestrictions();
            _layer.IsFocusLayer = false;
            if (_movie != null)
                _layer.ReleaseMovie(_movie);
            topScreen.RemoveLayer(_layer);
        }
        _vm?.OnFinalize();
        _layer = null;
        _movie = null;
        _vm = null;
    }
}