namespace ServeAsSoldier.Core;

// What the end of a service does with the gear (EnlistmentBehavior.LeaveLordPartyAction). Not saved.
internal enum ServiceEnd
{
    // Discharged by the lord face to face (buy-out, officer's leave, won plea): service kit handed in, own gear back on, baggage returned.
    KitReturned,
    // Retirement, vassalage: kit kept, baggage returned.
    KitKept,
    // Desertion (escaped or jailed) and every ending without a discharge (lord dead, captured, party-less or out of his kingdom; player captured): kit kept, baggage lost.
    BaggageLost
}
