using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Manages player credits and bet sizing with event notifications for UI decoupling.
    /// </summary>
    public sealed class WalletManager
    {
        private readonly int[] _betSteps;
        private readonly int _startingCredits;
        private int _betIndex;

        public int Credits { get; private set; }
        public int CurrentBet => _betSteps[_betIndex];
        public bool CanDecreaseBet => _betIndex > 0;
        public bool CanIncreaseBet => _betIndex < _betSteps.Length - 1;

        public event Action<int> OnCreditsChanged;
        public event Action<int> OnBetChanged;

        public WalletManager(int startingCredits, int[] betSteps, int defaultBetIndex = 0)
        {
            if (betSteps == null || betSteps.Length == 0)
            {
                throw new ArgumentException("Bet steps cannot be empty.", nameof(betSteps));
            }

            _startingCredits = Math.Max(0, startingCredits);
            _betSteps = betSteps;
            _betIndex = Math.Clamp(defaultBetIndex, 0, betSteps.Length - 1);
            Credits = _startingCredits;
        }

        public bool CanAffordSpin() => Credits >= CurrentBet;

        public bool TryPlaceBet()
        {
            if (!CanAffordSpin()) return false;

            Credits -= CurrentBet;
            OnCreditsChanged?.Invoke(Credits);
            return true;
        }

        public void AddWinnings(int amount)
        {
            if (amount <= 0) return;

            Credits += amount;
            OnCreditsChanged?.Invoke(Credits);
        }

        public void IncreaseBet()
        {
            if (!CanIncreaseBet) return;
            _betIndex++;
            OnBetChanged?.Invoke(CurrentBet);
        }

        public void DecreaseBet()
        {
            if (!CanDecreaseBet) return;
            _betIndex--;
            OnBetChanged?.Invoke(CurrentBet);
        }

        public void ResetCredits()
        {
            Credits = _startingCredits;
            OnCreditsChanged?.Invoke(Credits);
        }

        public void LoadSavedCredits(int savedAmount)
        {
            Credits = Math.Max(0, savedAmount);
        }
    }
}
