using System.Collections.Generic;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.SaveSystem;

namespace ServeAsSoldier.Data;

// Save-type registry. Enum ids are append-only; never reorder or reuse.
public class SaveDefiner() : SaveableTypeDefiner(SaveBaseId)
{
    private const int SaveBaseId = 1436500012;
    private const int DutyEnumId = 1;

    protected override void DefineEnumTypes() => AddEnumDefinition(typeof(Duty), DutyEnumId);

    protected override void DefineContainerDefinitions() => ConstructContainerDefinition(typeof(Dictionary<CharacterObject, Equipment>));
}