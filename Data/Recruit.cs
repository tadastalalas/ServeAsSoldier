using System;
using System.Xml.Serialization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Data;

// One <Recruit Id="…"/> entry of ModuleData\SaS_Additional_Troops.xml: an extra troop-tree root
// for its culture that EnlistmentBehavior.GetTroopsList adds on top of BasicTroop/EliteBasicTroop.
[Serializable]
public class Recruit
{
    [XmlAttribute]
    public string Id;

    public CharacterObject GetCharacter() => MBObjectManager.Instance.GetObject<CharacterObject>(Id);
}