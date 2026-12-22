using SlotGame.Audio;
using SlotGame.Machine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Displays player credits, current bet, win readout, streak badge,
    /// and binds HUD buttons to SlotMachineController.
    /// </summary>
    public class SlotHUDView : MonoBehaviour
    {
        [Header("Controller References")]
        [SerializeField] private SlotMachineController machineController;
        [SerializeField] private AudioFeedbackController audioController;

        [Header("Text Displays")]
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private TMP_Text betText;
        [SerializeField] private TMP_Text winAmountText;
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private TMP_Text streakBadgeText;
        [SerializeField] private TMP_Text spinButtonLabel;
        [SerializeField] private TMP_Text muteButtonLabel;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button decreaseBetButton;
        [SerializeField] private Button increaseBetButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button muteButton;

        private void Awake()
        {
            if (spinButton != null)
                spinButton.onClick.AddListener(() => machineController?.RequestSpinOrQuickStop());

            if (decreaseBetButton != null)
                decreaseBetButton.onClick.AddListener(() => machineController?.DecreaseBet());

            if (increaseBetButton != null)
                increaseBetButton.onClick.AddListener(() => machineController?.IncreaseBet());

            if (paytableButton != null)
                paytableButton.onClick.AddListener(() => machineController?.OpenPaytable());

            if (muteButton != null)
                muteButton.onClick.AddListener(HandleToggleMute);
        }

        private int _displayedCredits;
        private int _targetCredits;
        private Coroutine _creditsRollRoutine;

        public void SetCredits(int credits, bool immediate = false)
        {
            _targetCredits = credits;
            if (creditsText == null) return;

            if (immediate || !gameObject.activeInHierarchy)
            {
                _displayedCredits = credits;
                creditsText.text = credits.ToString("N0");
                return;
            }

            if (_creditsRollRoutine != null)
            {
                StopCoroutine(_creditsRollRoutine);
            }

            _creditsRollRoutine = StartCoroutine(RollCreditsCoroutine());
        }

        private System.Collections.IEnumerator RollCreditsCoroutine()
        {
            int start = _displayedCredits;
            float duration = 0.45f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _displayedCredits = Mathf.RoundToInt(Mathf.Lerp(start, _targetCredits, t));
                creditsText.text = _displayedCredits.ToString("N0");
                yield return null;
            }

            _displayedCredits = _targetCredits;
            creditsText.text = _targetCredits.ToString("N0");
            _creditsRollRoutine = null;
        }

        public void SetBet(int bet, bool canDecrease, bool canIncrease)
        {
            if (betText != null)
            {
                betText.text = bet.ToString("N0");
            }

            if (decreaseBetButton != null) decreaseBetButton.interactable = canDecrease;
            if (increaseBetButton != null) increaseBetButton.interactable = canIncrease;
        }

        public void SetWinDisplay(int winAmount, string statusMessage)
        {
            if (winAmountText != null)
            {
                winAmountText.text = winAmount > 0 ? $"+{winAmount:N0}" : "0";
            }

            if (statusBannerText != null)
            {
                statusBannerText.text = statusMessage;
            }
        }

        public void SetStreak(int streakCount, bool featureEnabled)
        {
            if (streakBadgeText == null) return;

            if (!featureEnabled || streakCount <= 0)
            {
                streakBadgeText.gameObject.SetActive(false);
                return;
            }

            streakBadgeText.gameObject.SetActive(true);
            streakBadgeText.text = $"STREAK: {streakCount}x";
        }

        public void SetControlsInteractable(bool canSpin, bool canQuickStop, bool canDecreaseBet, bool canIncreaseBet)
        {
            if (spinButton != null)
            {
                spinButton.interactable = canSpin || canQuickStop;
            }

            if (spinButtonLabel != null)
            {
                spinButtonLabel.text = canQuickStop ? "STOP" : "SPIN";
            }

            if (decreaseBetButton != null) decreaseBetButton.interactable = canSpin && canDecreaseBet;
            if (increaseBetButton != null) increaseBetButton.interactable = canSpin && canIncreaseBet;
            if (paytableButton != null) paytableButton.interactable = canSpin;
        }

        private void HandleToggleMute()
        {
            if (audioController == null) return;
            audioController.ToggleMute();

            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = audioController.IsMuted ? "SOUND: OFF" : "SOUND: ON";
            }
        }
    }
}
