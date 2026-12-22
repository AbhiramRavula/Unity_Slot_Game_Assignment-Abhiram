using System.Collections;
using SlotGame.Config;
using SlotGame.Machine;
using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Handles visual win celebration: pulsing the 3 matched center symbols
    /// and displaying a celebratory payout callout.
    /// </summary>
    public class WinCelebrationView : MonoBehaviour
    {
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text celebrationText;
        [SerializeField] private ParticleSystem winParticles;
        [SerializeField] private float pulseDuration = 1.1f;

        private Coroutine _pulseRoutine;

        private void Awake()
        {
            Hide();
        }

        public void ShowWin(int payout, SymbolDefinition symbol, ReelView[] reels)
        {
            if (bannerRoot != null) bannerRoot.SetActive(true);

            if (celebrationText != null)
            {
                string prefix = symbol != null && symbol.isJackpotSymbol ? "JACKPOT!" : "BIG WIN!";
                celebrationText.text = $"{prefix} +{payout:N0}";
            }

            if (winParticles != null)
            {
                winParticles.Play();
            }

            if (_pulseRoutine != null)
            {
                StopCoroutine(_pulseRoutine);
            }

            _pulseRoutine = StartCoroutine(PulseReelsCoroutine(reels));
        }

        public void Hide()
        {
            if (_pulseRoutine != null)
            {
                StopCoroutine(_pulseRoutine);
                _pulseRoutine = null;
            }

            if (bannerRoot != null) bannerRoot.SetActive(false);
            if (winParticles != null && winParticles.isPlaying)
            {
                winParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private IEnumerator PulseReelsCoroutine(ReelView[] reels)
        {
            if (reels == null) yield break;

            float elapsed = 0f;
            while (elapsed < pulseDuration)
            {
                elapsed += Time.deltaTime;
                float s = 1f + Mathf.Sin((elapsed / pulseDuration) * Mathf.PI * 4f) * 0.14f;
                Vector3 scale = new Vector3(s, s, 1f);

                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] != null && reels[i].CenterSlotTransform != null)
                    {
                        reels[i].CenterSlotTransform.localScale = scale;
                    }
                }

                yield return null;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null && reels[i].CenterSlotTransform != null)
                {
                    reels[i].CenterSlotTransform.localScale = Vector3.one;
                }
            }

            _pulseRoutine = null;
        }
    }
}
