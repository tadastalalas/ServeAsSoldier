namespace ServeAsSoldier.Core;

// How the last service with a lord ended (EnlistmentState.PastServiceEnds, EnlistmentBehavior.Return.cs). Saved as int, not as an enum type:
// append only, never renumber.
internal enum PastServiceEnd
{
    Other = 0,
    Retired = 1,
    Released = 2,
    Deserted = 3,
    Jailed = 4,
    Defected = 5,
    LordCaptured = 6,
    PlayerCaptured = 7,
}
