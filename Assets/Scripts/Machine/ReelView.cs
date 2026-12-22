using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Machine
{
    /// <summary>
    /// Controls a single vertical slot reel inside a RectMask2D viewport.
    /// Uses a 3-slot pooling strip (above, center payline, below) that wraps seamlessly
    /// during high-speed spin and settles onto the predetermined target symbol with an overshoot curve.
    /// </summary>
    public class ReelView : MonoBehaviour
    {
        [Header("Layout")]
        [Tooltip("Vertical spacing (in UI pixels) between consecutive symbols on the reel strip.")]
        [SerializeField] private float symbolSpacing = 140f;

        [Tooltip("Uniform size of each symbol Image inside the reel window.")]
        [SerializeField] private Vector2 symbolSize = new Vector2(110f, 110f);

        private readonly List<RectTransform> _slotRects = new List<RectTransform>(3);
        private readonly List<Image> _slotImages = new List<Image>(3);

        private PaytableConfig _paytable;
        private SlotMachineConfig _config;
        private Coroutine _spinRoutine;

        private bool _isSpinning;
        private bool _stopRequested;
        private int _targetSymbolIndex;
        private int _currentCenterIndex;
        private Action _onStopped;
        private Action _onTick;

        public bool IsSpinning => _isSpinning;
        public RectTransform CenterSlotTransform => _slotRects.Count > 1 ? _slotRects[1] : null;

        /// <summary>
        /// Builds the 3-slot vertical strip and displays the initial symbol at the center payline.
        /// </summary>
        public void Initialize(PaytableConfig paytable, SlotMachineConfig config, int initialSymbolIndex, Action onTick = null)
        {
            _paytable = paytable;
            _config = config;
            _onTick = onTick;
            _currentCenterIndex = WrapSymbolIndex(initialSymbolIndex);

            EnsureSlotPool();
            ApplyStaticPositions(_currentCenterIndex);
        }

        /// <summary>
        /// Begins the anticipation wind-up followed by continuous vertical scrolling.
        /// </summary>
        public void StartSpin()
        {
            if (_spinRoutine != null)
            {
                StopCoroutine(_spinRoutine);
            }

            _isSpinning = true;
            _stopRequested = false;
            _onStopped = null;
            _spinRoutine = StartCoroutine(SpinCoroutine());
        }

        /// <summary>
        /// Signals the reel to decelerate and lock onto targetSymbolIndex.
        /// </summary>
        public void StopAt(int targetSymbolIndex, Action onStopped = null)
        {
            _targetSymbolIndex = WrapSymbolIndex(targetSymbolIndex);
            _onStopped = onStopped;
            _stopRequested = true;
        }

        private IEnumerator SpinCoroutine()
        {
            // Phase 1: Anticipation wind-up (slight upward nudge before dropping).
            float elapsed = 0f;
            float antDur = Mathf.Max(0.01f, _config.anticipationDuration);
            while (elapsed < antDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / antDur);
                float offset = Mathf.Sin(t * Mathf.PI) * _config.anticipationOffset;
                SetStripOffset(offset);
                yield return null;
            }

            SetStripOffset(0f);

            // Phase 2: Continuous high-speed downward scroll with seamless symbol recycling.
            float scrollOffset = 0f;
            while (!_stopRequested)
            {
                scrollOffset -= _config.spinSpeed * Time.deltaTime;

                while (scrollOffset <= -symbolSpacing)
                {
                    scrollOffset += symbolSpacing;
                    _currentCenterIndex = WrapSymbolIndex(_currentCenterIndex + 1);
                    ApplyStripSprites(_currentCenterIndex);
                    _onTick?.Invoke();
                }

                SetStripOffset(scrollOffset);
                yield return null;
            }

            // Phase 3: Align target symbol one step above center, scroll down into center with overshoot settle.
            int preTargetTop = WrapSymbolIndex(_targetSymbolIndex);
            _slotImages[0].sprite = _paytable.symbols[preTargetTop].sprite;
            _slotImages[1].sprite = _paytable.symbols[WrapSymbolIndex(_targetSymbolIndex - 1)].sprite;
            _slotImages[2].sprite = _paytable.symbols[WrapSymbolIndex(_targetSymbolIndex - 2)].sprite;

            float settleElapsed = 0f;
            float settleDur = Mathf.Max(0.05f, _config.settleDuration);
            float startY = symbolSpacing;

            // Temporarily shift slots so slot[0] (our target) travels from +symbolSpacing down to 0.
            while (settleElapsed < settleDur)
            {
                settleElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(settleElapsed / settleDur);
                float curveVal = _config.settleCurve.Evaluate(t);
                float travel = Mathf.LerpUnclamped(startY, 0f, curveVal);

                _slotRects[0].anchoredPosition = new Vector2(0f, travel);
                _slotRects[1].anchoredPosition = new Vector2(0f, travel - symbolSpacing);
                _slotRects[2].anchoredPosition = new Vector2(0f, travel - symbolSpacing * 2f);
                yield return null;
            }

            // Snap cleanly to resting positions with target symbol centered in slot[1].
            _currentCenterIndex = _targetSymbolIndex;
            ApplyStaticPositions(_currentCenterIndex);

            _isSpinning = false;
            _spinRoutine = null;
            _onStopped?.Invoke();
        }

        private void EnsureSlotPool()
        {
            if (_slotRects.Count == 3) return;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _slotRects.Clear();
            _slotImages.Clear();

            for (int i = 0; i < 3; i++)
            {
                GameObject go = new GameObject($"SymbolSlot_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = symbolSize;

                Image img = go.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;

                _slotRects.Add(rt);
                _slotImages.Add(img);
            }
        }

        private void ApplyStaticPositions(int centerIndex)
        {
            ApplyStripSprites(centerIndex);
            SetStripOffset(0f);
        }

        private void ApplyStripSprites(int centerIndex)
        {
            if (_paytable == null || _paytable.symbols.Count == 0) return;

            int topIdx = WrapSymbolIndex(centerIndex + 1);
            int midIdx = WrapSymbolIndex(centerIndex);
            int botIdx = WrapSymbolIndex(centerIndex - 1);

            _slotImages[0].sprite = _paytable.symbols[topIdx].sprite;
            _slotImages[1].sprite = _paytable.symbols[midIdx].sprite;
            _slotImages[2].sprite = _paytable.symbols[botIdx].sprite;
        }

        private void SetStripOffset(float yOffset)
        {
            _slotRects[0].anchoredPosition = new Vector2(0f, symbolSpacing + yOffset);
            _slotRects[1].anchoredPosition = new Vector2(0f, yOffset);
            _slotRects[2].anchoredPosition = new Vector2(0f, -symbolSpacing + yOffset);
        }

        private int WrapSymbolIndex(int index)
        {
            int count = _paytable.symbols.Count;
            if (count == 0) return 0;
            return ((index % count) + count) % count;
        }
    }
}
