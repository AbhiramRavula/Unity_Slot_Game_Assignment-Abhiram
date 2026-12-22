using System.Collections.Generic;
using NUnit.Framework;
using SlotGame.Config;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Tests
{
    public class SlotGameTests
    {
        private sealed class SequenceRng : IRandomNumberGenerator
        {
            private readonly Queue<int> _values;
            public SequenceRng(params int[] values) => _values = new Queue<int>(values);
            public int NextInt(int minInclusive, int maxExclusive) => _values.Dequeue();
        }

        private PaytableConfig _paytable;

        [SetUp]
        public void SetUp()
        {
            _paytable = ScriptableObject.CreateInstance<PaytableConfig>();
            _paytable.enableStreakMultiplier = true;
            _paytable.maxStreakMultiplier = 3;
            _paytable.enableTwoOfAKindJackpotRespin = true;

            _paytable.symbols = new List<SymbolDefinition>
            {
                CreateSymbol("seven", "Lucky 7", weight: 10, mult: 50, isJackpot: true),
                CreateSymbol("bar", "Triple BAR", weight: 20, mult: 20, isJackpot: false),
                CreateSymbol("bell", "Golden Bell", weight: 30, mult: 10, isJackpot: false),
                CreateSymbol("cherry", "Cherry", weight: 40, mult: 5, isJackpot: false),
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (SymbolDefinition sym in _paytable.symbols)
            {
                Object.DestroyImmediate(sym);
            }

            Object.DestroyImmediate(_paytable);
        }

        [Test]
        public void Evaluate_ThreeOfAKind_AwardsExpectedBasePayout()
        {
            var evaluator = new SlotOutcomeEvaluator(new SystemRandomGenerator(42));
            SpinResult result = evaluator.Evaluate(_paytable, new[] { 0, 0, 0 }, betAmount: 10, currentStreak: 0, allowRespin: true);

            Assert.IsTrue(result.IsWin);
            Assert.IsFalse(result.IsFreeRespin);
            Assert.AreEqual(500, result.Payout); // 10 * 50 * 1x streak
            Assert.AreEqual("seven", result.WinningSymbol.id);
        }

        [Test]
        public void Evaluate_StreakMultiplier_CapsAtMaxStreak()
        {
            var evaluator = new SlotOutcomeEvaluator(new SystemRandomGenerator(42));

            // currentStreak = 5 -> nextStreak = 6, capped at maxStreakMultiplier (3)
            SpinResult result = evaluator.Evaluate(_paytable, new[] { 3, 3, 3 }, betAmount: 20, currentStreak: 5, allowRespin: true);

            Assert.IsTrue(result.IsWin);
            Assert.AreEqual(3, result.StreakMultiplierApplied);
            Assert.AreEqual(20 * 5 * 3, result.Payout);
        }

        [Test]
        public void Evaluate_TwoJackpots_TriggersFreeRespinOnlyWhenAllowed()
        {
            var evaluator = new SlotOutcomeEvaluator(new SystemRandomGenerator(42));

            SpinResult first = evaluator.Evaluate(_paytable, new[] { 0, 0, 3 }, betAmount: 10, currentStreak: 0, allowRespin: true);
            Assert.IsFalse(first.IsWin);
            Assert.IsTrue(first.IsFreeRespin);

            SpinResult afterRespin = evaluator.Evaluate(_paytable, new[] { 0, 0, 3 }, betAmount: 10, currentStreak: 0, allowRespin: false);
            Assert.IsFalse(afterRespin.IsWin);
            Assert.IsFalse(afterRespin.IsFreeRespin);
            Assert.AreEqual(0, afterRespin.Payout);
        }

        [Test]
        public void RollSpinOutcome_RespectsWeightedDistributionOverManySpins()
        {
            var evaluator = new SlotOutcomeEvaluator(new SystemRandomGenerator(12345));
            int[] counts = new int[4];
            const int totalSpins = 10000;

            for (int i = 0; i < totalSpins; i++)
            {
                int idx = evaluator.RollSingleSymbolIndex(_paytable);
                counts[idx]++;
            }

            // Weights are 10, 20, 30, 40 -> Cherries (idx 3) should appear roughly 4x as often as 7s (idx 0).
            Assert.Greater(counts[3], counts[2]);
            Assert.Greater(counts[2], counts[1]);
            Assert.Greater(counts[1], counts[0]);
        }

        [Test]
        public void WalletManager_EnforcesBetBoundsAndInsufficientFunds()
        {
            var wallet = new WalletManager(startingCredits: 30, betSteps: new[] { 10, 25, 50 }, defaultBetIndex: 0);

            Assert.IsTrue(wallet.TryPlaceBet());
            Assert.AreEqual(20, wallet.Credits);

            wallet.IncreaseBet(); // 25
            Assert.AreEqual(25, wallet.CurrentBet);
            Assert.IsFalse(wallet.CanAffordSpin());
            Assert.IsFalse(wallet.TryPlaceBet());

            wallet.DecreaseBet(); // back to 10
            Assert.IsTrue(wallet.TryPlaceBet());
            wallet.ResetCredits();
            Assert.AreEqual(30, wallet.Credits);
        }

        private static SymbolDefinition CreateSymbol(string id, string name, int weight, int mult, bool isJackpot)
        {
            var sym = ScriptableObject.CreateInstance<SymbolDefinition>();
            sym.id = id;
            sym.displayName = name;
            sym.weight = weight;
            sym.threeOfAKindMultiplier = mult;
            sym.isJackpotSymbol = isJackpot;
            return sym;
        }
    }
}
