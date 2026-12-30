using System;

namespace ServeAsSoldier.Data;

// User-facing toggles and the XP table only. Gameplay tunables go to Core\Balance.
// Field names are the xml element names in _Module\Settings.xml; initializers are the defaults a missing element falls back to.
[Serializable]
public class Settings
{
    // ── New game ───────────────────────────────────────────────────────────
    // Allegiance and Experience screens at the end of character creation (Behaviors\StartingOptions).
    public bool AllegianceAndExperienceScreensEnabled = true;

    // ── Service XP ─────────────────────────────────────────────────────────
    public int DailyXP = 32;

    // Warband XP needed to reach the next tier (index = current tier).
    public int Level1XP = 1840;
    public int Level2XP = 3750;
    public int Level3XP = 6230;
    public int Level4XP = 9870;
    public int Level5XP = 14780;
    public int Level6XP = 20940;
    public int Level7XP = 27310;

    // ── Vassalage ──────────────────────────────────────────────────────────
    // The ruler's offer at the highest rank (EnlistmentBehavior.Ticks.cs). false = never made; one already made stays open.
    public bool VassalageOfferEnabled = true;

    // ── Random events ──────────────────────────────────────────────────────
    public bool AllowEventBattleSkip = true;

    // Base-game battle renown and influence for the player while enlisted (Patches\MapEventPartySetRenownInfluencePatch). SaS's own renown stays.
    public bool LordBattleRenownEnabled = false;    // battles the player joins with the lord
    public bool EventBattleRenownEnabled = false;   // the player's own fights: random events, cavalry sorties

    public bool BanditAmbushEnabled = true;
    public int BanditAmbushChance = 2500;           // 1-in-N per hourly tick

    public bool RivalGangEnabled = true;
    public int RivalGangChance = 5;                 // % per town entry

    public bool TownRobberEnabled = true;
    public int TownRobberChance = 5;                // % per town entry

    public bool ExtortionByDesertersEnabled = true;
    public int ExtortionByDesertersChance = 5;      // % per village entry

    public bool IllegalPoachersEnabled = true;
    public int IllegalPoachersChance = 2;           // % per village entry
    
    public bool TrainTroopsEnabled = true;
    public int TrainTroopsChance = 5;               // % per town entry
    
    public bool AbandonedOrphanEnabled = true;
    public int AbandonedOrphanChance = 10;          // % per village raid the lord's side completes
    
    // ── Arena ──────────────────────────────────────────────────────────────
    // "Train your troops" in a town's arena menu while not enlisted (Behaviors\OwnTroopsTrainingBehavior).
    public bool OwnTroopsTrainingEnabled = true;

    // ── Weaponsmith ────────────────────────────────────────────────────────
    // false = a shield from the weaponsmith replaces the worn one, as in the vanilla inventory (EnlistmentBehavior.HandOutToCharacter).
    public bool AllowMultipleShields = false;

    // ── Messages ───────────────────────────────────────────────────────────
    // Chat line when an SaS perk effect is applied (Core\PerkMessages).
    public bool ShowPerkMessages = true;
    
    // ── Technical settings (always the last group; LoggingEnabled always its last entry) ──
    // [TimeTrace] lines in the SaS log (Diagnostics\SaSTimeTrace): time / menu / battle flow while enlisted, for time-flow bug reports.
    public bool TimeTraceLog = false;

    // "Logging for debugging": debug detail lines in the SaS log (SaSLogger.Debug). Warnings and errors are written either way.
    public bool LoggingEnabled = false;
}