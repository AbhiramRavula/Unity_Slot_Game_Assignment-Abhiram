using System;
using SlotGame.Config;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable result of evaluating a 3-reel spin outcome.
    /// </summary>
    public readonly struct SpinResult
    {
        public bool IsWin { get; }
        public bool IsFreeRespin { get; }
        public int Payout { get; }
        public int StreakMultiplierApplied { get; }
        public SymbolDefinition WinningSymbol { get; }
        public int[] ReelSymbolIndices { get; }

        public SpinResult(
            bool isWin,
            bool isFreeRespin,
            int payout,
            int streakMultiplierApplied,
            SymbolDefinition winningSymbol,
            int[] reelSymbolIndices)
        {
            IsWin = isWin;
            IsFreeRespin = isFreeRespin;
            Payout = payout;
            StreakMultiplierApplied = streakMultiplierApplied;
            WinningSymbol = winningSymbol;
            ReelSymbolIndices = reelSymbolIndices;
        }
    }

    /// <summary>
    /// Pure C# domain service responsible for rolling weighted reel outcomes and calculating payouts.
    /// Separated from MonoBehaviours so all game math can be verified via EditMode unit tests.
    /// </summary>
    public sealed class SlotOutcomeEvaluator
    {
        private readonly IRandomNumberGenerator _rng;

        public SlotOutcomeEvaluator(IRandomNumberGenerator rng)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        /// <summary>
        /// Rolls 3 independent symbol indices using weighted random selection from the PaytableConfig.
        /// </summary>
        public int[] RollSpinOutcome(PaytableConfig paytable, int reelCount = 3)
        {
            ValidatePaytable(paytable);

            int[] indices = new int[reelCount];
            for (int r = 0; r < reelCount; r++)
            {
                indices[r] = RollSingleSymbolIndex(paytable);
            }

            return indices;
        }

        /// <summary>
        /// Rolls a single symbol index using cumulative weight buckets.
        /// </summary>
        public int RollSingleSymbolIndex(PaytableConfig paytable)
        {
            ValidatePaytable(paytable);

            int totalWeight = paytable.GetTotalWeight();
            int roll = _rng.NextInt(0, totalWeight);
            int cumulative = 0;

            for (int i = 0; i < paytable.symbols.Count; i++)
            {
                SymbolDefinition symbol = paytable.symbols[i];
                if (symbol == null) continue;

                cumulative += Math.Max(1, symbol.weight);
                if (roll < cumulative)
                {
                    return i;
                }
            }

            return paytable.symbols.Count - 1;
        }

        /// <summary>
        /// Evaluates the 3 landed reel indices against the paytable and current win streak.
        /// </summary>
        public SpinResult Evaluate(PaytableConfig paytable, int[] reelIndices, int betAmount, int currentStreak, bool allowRespin)
        {
            ValidatePaytable(paytable);
            if (reelIndices == null || reelIndices.Length != 3)
            {
                throw new ArgumentException("SlotOutcomeEvaluator expects exactly 3 reel indices.", nameof(reelIndices));
            }

            // Core Rule: Player wins when all 3 slots show the exact same symbol.
            bool allMatch = reelIndices[0] == reelIndices[1] && reelIndices[1] == reelIndices[2];
            if (allMatch)
            {
                SymbolDefinition matched = paytable.symbols[reelIndices[0]];
                int nextStreak = currentStreak + 1;
                int streakMult = paytable.enableStreakMultiplier
                    ? Math.Min(nextStreak, paytable.maxStreakMultiplier)
                    : 1;

                int payout = betAmount * matched.threeOfAKindMultiplier * streakMult;

                return new SpinResult(
                    isWin: true,
                    isFreeRespin: false,
                    payout: payout,
                    streakMultiplierApplied: streakMult,
                    winningSymbol: matched,
                    reelSymbolIndices: reelIndices
                );
            }

            // Bonus Rule: Landing 2 Jackpot symbols on Reels 1 & 2 triggers a dramatic free respin of Reel 3.
            if (allowRespin && paytable.enableTwoOfAKindJackpotRespin && reelIndices[0] == reelIndices[1])
            {
                SymbolDefinition first = paytable.symbols[reelIndices[0]];
                if (first != null && first.isJackpotSymbol)
                {
                    return new SpinResult(
                        isWin: false,
                        isFreeRespin: true,
                        payout: 0,
                        streakMultiplierApplied: 1,
                        winningSymbol: null,
                        reelSymbolIndices: reelIndices
                    );
                }
            }

            return new SpinResult(
                isWin: false,
                isFreeRespin: false,
                payout: 0,
                streakMultiplierApplied: 1,
                winningSymbol: null,
                reelSymbolIndices: reelIndices
            );
        }

        private static void ValidatePaytable(PaytableConfig paytable)
        {
            if (paytable == null || paytable.symbols == null || paytable.symbols.Count == 0)
            {
                throw new InvalidOperationException("PaytableConfig must contain at least one SymbolDefinition.");
            }
        }
    }
}
