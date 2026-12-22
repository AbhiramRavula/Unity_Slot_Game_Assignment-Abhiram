using System;
using System.Collections;
using SlotGame.Audio;
using SlotGame.Config;
using SlotGame.Core;
using SlotGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlotGame.Machine
{
    /// <summary>
    /// Top-level orchestrator for the slot machine state machine, coordinating RNG outcomes,
    /// staggered reel animations, wallet transactions, bonus respins, and UI/audio feedback.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private PaytableConfig paytableConfig;
        [SerializeField] private SlotMachineConfig machineConfig;

        [Header("Machine Components")]
        [SerializeField] private ReelView[] reels = new ReelView[3];
        [SerializeField] private LeverController leverController;

        [Header("UI & Feedback")]
        [SerializeField] private SlotHUDView hudView;
        [SerializeField] private PaytablePopupView paytablePopup;
        [SerializeField] private ConfirmPopupView refillPopup;
        [SerializeField] private WinCelebrationView winCelebration;
        [SerializeField] private AudioFeedbackController audioController;

        private const string CreditsPrefKey = "SlotGame_Credits";
        private const string BestWinPrefKey = "SlotGame_BestWin";

        private WalletManager _wallet;
        private SlotOutcomeEvaluator _evaluator;
        private SlotGameState _state = SlotGameState.Idle;

        private int _winStreak;
        private int _lastWinAmount;
        private int _bestWinAmount;
        private bool _quickStopRequested;
        private Coroutine _spinSequenceRoutine;

        public SlotGameState CurrentState => _state;

        private void Awake()
        {
            _bestWinAmount = PlayerPrefs.GetInt(BestWinPrefKey, 0);

            _wallet = new WalletManager(
                machineConfig.startingCredits,
                machineConfig.betSteps,
                machineConfig.defaultBetIndex
            );

            if (PlayerPrefs.HasKey(CreditsPrefKey))
            {
                _wallet.LoadSavedCredits(PlayerPrefs.GetInt(CreditsPrefKey, machineConfig.startingCredits));
            }
            _evaluator = new SlotOutcomeEvaluator(new SystemRandomGenerator());

            // Initialize reels with staggered default symbols so the machine looks vibrant at launch.
            for (int i = 0; i < reels.Length; i++)
            {
                int initialIdx = i % paytableConfig.symbols.Count;
                Action tickCallback = i == 0 && audioController != null
                    ? audioController.PlayReelTick
                    : null;

                reels[i].Initialize(paytableConfig, machineConfig, initialIdx, tickCallback);
            }
        }

        private void OnEnable()
        {
            _wallet.OnCreditsChanged += HandleCreditsChanged;
            _wallet.OnBetChanged += HandleBetChanged;

            if (leverController != null)
            {
                leverController.OnLeverPulled += RequestSpinOrQuickStop;
            }
        }

        private void OnDisable()
        {
            _wallet.OnCreditsChanged -= HandleCreditsChanged;
            _wallet.OnBetChanged -= HandleBetChanged;

            if (leverController != null)
            {
                leverController.OnLeverPulled -= RequestSpinOrQuickStop;
            }
        }

        private void Start()
        {
            RefreshAllUI();
        }

        private void Update()
        {
            // Allow Spacebar or Enter for fast keyboard testing in Editor and WebGL.
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                if ((paytablePopup == null || !paytablePopup.IsOpen) &&
                    (refillPopup == null || !refillPopup.IsOpen))
                {
                    RequestSpinOrQuickStop();
                }
            }
        }

        public void RequestSpinOrQuickStop()
        {
            if (_state == SlotGameState.Spinning)
            {
                _quickStopRequested = true;
                return;
            }

            if (_state != SlotGameState.Idle) return;

            if (!_wallet.CanAffordSpin())
            {
                PromptCreditRefill();
                return;
            }

            StartSpin();
        }

        public void IncreaseBet()
        {
            if (_state != SlotGameState.Idle) return;
            _wallet.IncreaseBet();
        }

        public void DecreaseBet()
        {
            if (_state != SlotGameState.Idle) return;
            _wallet.DecreaseBet();
        }

        public void OpenPaytable()
        {
            if (paytablePopup != null)
            {
                paytablePopup.Show(paytableConfig);
            }
        }

        private void StartSpin()
        {
            if (!_wallet.TryPlaceBet()) return;

            _lastWinAmount = 0;
            _quickStopRequested = false;
            SetState(SlotGameState.Spinning);

            if (winCelebration != null) winCelebration.Hide();
            if (leverController != null) leverController.PlayPullAnimation();
            if (audioController != null) audioController.PlayLeverPull();

            hudView?.SetWinDisplay(0, "SPINNING...");

            // Determine outcome upfront via RNG so animation smoothly lands on the fair result.
            int[] targetIndices = _evaluator.RollSpinOutcome(paytableConfig, reels.Length);
            _spinSequenceRoutine = StartCoroutine(SpinSequenceCoroutine(targetIndices, allowRespin: true));
        }

        private IEnumerator SpinSequenceCoroutine(int[] targetIndices, bool allowRespin)
        {
            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].StartSpin();
            }

            // Wait base spin duration (or break early if player requests quick-stop).
            float elapsed = 0f;
            while (elapsed < machineConfig.baseSpinDuration && !_quickStopRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            SetState(SlotGameState.Stopping);

            // Stop reels left-to-right with stagger (or fast stagger on quick-stop).
            bool nearMissSuspense = targetIndices.Length >= 2 && targetIndices[0] == targetIndices[1];
            for (int i = 0; i < reels.Length; i++)
            {
                // Add dramatic suspense pause before Reel 3 stops when Reels 1 & 2 match.
                if (i == 2 && nearMissSuspense && !_quickStopRequested)
                {
                    hudView?.SetWinDisplay(0, "MATCHING PAIR! HOLD ON...");
                    yield return new WaitForSeconds(0.55f);
                }

                bool reelFinished = false;
                reels[i].StopAt(targetIndices[i], () =>
                {
                    reelFinished = true;
                    audioController?.PlayReelStop();
                });

                if (i < reels.Length - 1)
                {
                    float stagger = _quickStopRequested ? 0.08f : machineConfig.reelStopStagger;
                    yield return new WaitForSeconds(stagger);
                }
                else
                {
                    while (!reelFinished) yield return null;
                }
            }

            SpinResult result = _evaluator.Evaluate(
                paytableConfig,
                targetIndices,
                _wallet.CurrentBet,
                _winStreak,
                allowRespin
            );

            if (result.IsFreeRespin)
            {
                yield return HandleFreeRespinCoroutine(targetIndices);
                yield break;
            }

            CompleteSpinEvaluation(result);
        }

        private IEnumerator HandleFreeRespinCoroutine(int[] currentIndices)
        {
            SetState(SlotGameState.Respinning);
            audioController?.PlayRespinChime();
            hudView?.SetWinDisplay(0, "LUCKY 77! FREE RESPIN!");

            yield return new WaitForSeconds(0.55f);

            // Hold Reels 1 & 2, respin only Reel 3.
            int newThirdIndex = _evaluator.RollSingleSymbolIndex(paytableConfig);
            currentIndices[2] = newThirdIndex;

            reels[2].StartSpin();
            yield return new WaitForSeconds(machineConfig.baseSpinDuration * 0.85f);

            bool thirdFinished = false;
            reels[2].StopAt(newThirdIndex, () =>
            {
                thirdFinished = true;
                audioController?.PlayReelStop();
            });
            while (!thirdFinished) yield return null;

            SpinResult respinResult = _evaluator.Evaluate(
                paytableConfig,
                currentIndices,
                _wallet.CurrentBet,
                _winStreak,
                allowRespin: false
            );

            CompleteSpinEvaluation(respinResult);
        }

        private void CompleteSpinEvaluation(SpinResult result)
        {
            if (result.IsWin)
            {
                _winStreak++;
                _lastWinAmount = result.Payout;
                if (result.Payout > _bestWinAmount)
                {
                    _bestWinAmount = result.Payout;
                    PlayerPrefs.SetInt(BestWinPrefKey, _bestWinAmount);
                }

                _wallet.AddWinnings(result.Payout);

                SetState(SlotGameState.Celebrating);
                audioController?.PlayWinFanfare();

                string banner = result.StreakMultiplierApplied > 1
                    ? $"{result.WinningSymbol.displayName} x3! ({result.StreakMultiplierApplied}x STREAK)"
                    : $"{result.WinningSymbol.displayName} x3 WIN!";

                hudView?.SetWinDisplay(result.Payout, banner);
                hudView?.SetStreak(_winStreak, paytableConfig.enableStreakMultiplier);
                winCelebration?.ShowWin(result.Payout, result.WinningSymbol, reels);
            }
            else
            {
                _winStreak = 0;
                hudView?.SetWinDisplay(0, "TRY AGAIN");
                hudView?.SetStreak(0, paytableConfig.enableStreakMultiplier);
            }

            SetState(SlotGameState.Idle);
        }

        private void PromptCreditRefill()
        {
            if (refillPopup == null)
            {
                _wallet.ResetCredits();
                return;
            }

            refillPopup.Show(
                "OUT OF CREDITS!\nRefill your balance to keep spinning?",
                onYes: () =>
                {
                    _winStreak = 0;
                    _wallet.ResetCredits();
                    RefreshAllUI();
                },
                onNo: null
            );
        }

        private void SetState(SlotGameState newState)
        {
            _state = newState;
            bool canSpin = _state == SlotGameState.Idle;
            bool canQuickStop = _state == SlotGameState.Spinning;

            hudView?.SetControlsInteractable(canSpin, canQuickStop, _wallet.CanDecreaseBet, _wallet.CanIncreaseBet);
            leverController?.SetInteractable(canSpin);
        }

        private void HandleCreditsChanged(int credits)
        {
            PlayerPrefs.SetInt(CreditsPrefKey, credits);
            PlayerPrefs.Save();
            hudView?.SetCredits(credits);
        }

        private void HandleBetChanged(int bet)
        {
            hudView?.SetBet(bet, _wallet.CanDecreaseBet, _wallet.CanIncreaseBet);
        }

        private void RefreshAllUI()
        {
            hudView?.SetCredits(_wallet.Credits, immediate: true);
            hudView?.SetBet(_wallet.CurrentBet, _wallet.CanDecreaseBet, _wallet.CanIncreaseBet);
            hudView?.SetWinDisplay(_lastWinAmount, "PULL LEVER OR SPIN!");
            hudView?.SetStreak(_winStreak, paytableConfig.enableStreakMultiplier);
            SetState(SlotGameState.Idle);
        }
    }
}
