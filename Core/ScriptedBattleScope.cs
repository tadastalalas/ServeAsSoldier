using System;

namespace ServeAsSoldier.Core;

// Holds EnlistmentState.ScriptedBattle = true for one using-block (FinalizeBattle/Finish of a scripted event battle).
// Dispose clears it even if the body throws, so FourberieCompat never sees a stale flag.
internal readonly struct ScriptedBattleScope : IDisposable
{
    public static ScriptedBattleScope Enter()
    {
        EnlistmentState.ScriptedBattle = true;
        return default;
    }

    public void Dispose() => EnlistmentState.ScriptedBattle = false;
}