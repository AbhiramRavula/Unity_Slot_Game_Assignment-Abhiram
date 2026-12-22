using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Config
{
    /// <summary>
    /// Central paytable and bonus-rule configuration for the slot machine.
    /// </summary>
    [CreateAssetMenu(fileName = "PaytableConfig", menuName = "Slot Game/Paytable Config")]
    public class PaytableConfig : ScriptableObject
    {
        [Header("Available Symbols")]
        [Tooltip("Ordered list of symbols that appear on each reel.")]
        public List<SymbolDefinition> symbols = new List<SymbolDefinition>();

        [Header("Bonus Features")]
        [Tooltip("When enabled, consecutive wins build a streak multiplier up to maxStreakMultiplier.")]
        public bool enableStreakMultiplier = true;

        [Tooltip("Maximum multiplier applied from consecutive wins (1 = no bonus, 3 = up to 3x win).")]
        [Range(1, 5)]
        public int maxStreakMultiplier = 3;

        [Tooltip("When enabled, landing 2 Jackpot symbols on reels 1 & 2 grants a free respin on reel 3.")]
        public bool enableTwoOfAKindJackpotRespin = true;

        /// <summary>
        /// Sums all symbol weights for weighted random selection.
        /// </summary>
        public int GetTotalWeight()
        {
            int total = 0;
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i] != null)
                {
                    total += Mathf.Max(1, symbols[i].weight);
                }
            }

            return total;
        }
    }
}
