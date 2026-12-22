using UnityEngine;

namespace SlotGame.Config
{
    /// <summary>
    /// Represents a single slot symbol's identity, visual sprite, RNG weight, and payout multiplier.
    /// Stored as a ScriptableObject so designers can tune odds and payouts without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "Symbol_New", menuName = "Slot Game/Symbol Definition")]
    public class SymbolDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique identifier used in outcome evaluation and bonus checks (e.g., 'seven', 'bar', 'bell', 'cherry').")]
        public string id = "cherry";

        [Tooltip("Human-readable name displayed in the paytable and win banner.")]
        public string displayName = "Cherry";

        [Header("Visuals")]
        public Sprite sprite;

        [Header("RNG & Payouts")]
        [Tooltip("Relative probability weight on each reel. Higher weight = appears more frequently.")]
        [Min(1)]
        public int weight = 10;

        [Tooltip("Payout multiplier when all 3 reels land on this symbol (Total Win = Bet * Multiplier).")]
        [Min(1)]
        public int threeOfAKindMultiplier = 5;

        [Tooltip("Marks this symbol as the high-value Jackpot symbol (eligible for 2-of-a-kind Free Respin if enabled).")]
        public bool isJackpotSymbol;
    }
}
