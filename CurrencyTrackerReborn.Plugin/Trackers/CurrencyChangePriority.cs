namespace CurrencyTrackerReborn.Trackers;

/// <summary>
/// Precedence for competing observations of the same tracked balance.
/// Higher values provide more specific context and win over lower values.
/// </summary>
public enum CurrencyChangePriority
{
    // Baseline observations. ContextualTracker is the fallback for a caller without
    // a more specific source; general inventory and chat observations sit below it.
    GeneralInventory = 0,
    ChatObservation = 10,
    UserAction = 20,
    ContextualTracker = 90,

    // Currency-only spending signals.
    TeleportCost = 100,
    WarpCost = 110,
    GoldSaucer = 120,

    // Gameplay reward contexts.
    DutyReward = 200,
    FateReward = 210,
    MobDrop = 220,
    QuestReward = 230,
    TripleTriad = 240,

    // Explicit item or currency exchanges.
    Trade = 300,
    Exchange = 310,
    SpecialExchange = 320,
    LetterAttachment = 330,
    IslandSanctuary = 340,

    // Storage views have dedicated inventory categories and should beat broad captures.
    Retainer = 400,
    SaddleBag = 410,
    PremiumSaddleBag = 420
}
