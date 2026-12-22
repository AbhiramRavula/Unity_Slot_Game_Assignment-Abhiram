using System.Collections;
using System.Collections.Generic;
using SlotGame.Config;
using SlotGame.Machine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Handles visual win celebration: pulsing the 3 matched center symbols,
    /// popping in the win banner, and spawning a uGUI golden sparkle/confetti burst
    /// (guaranteed to render cleanly on any render pipeline and WebGL).
    /// </summary>
    public class WinCelebrationView : MonoBehaviour
    {
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text celebrationText;
        [SerializeField] private RectTransform particleContainer;
        [SerializeField] private float pulseDuration = 1.6f;

        private struct UiParticle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float SpinSpeed;
            public float Lifetime;
            public float Age;
            public float StartScale;
        }

        private readonly List<UiParticle> _particles = new List<UiParticle>();
        private Sprite _sparkleSprite;
        private Coroutine _pulseRoutine;
        private Coroutine _particleRoutine;

        private void Awake()
        {
            _sparkleSprite = CreateCircleSprite();
            Hide();
        }

        public void ShowWin(int payout, SymbolDefinition symbol, ReelView[] reels)
        {
            if (bannerRoot != null)
            {
                bannerRoot.SetActive(true);
                bannerRoot.transform.localScale = Vector3.one * 0.5f;
            }

            if (celebrationText != null)
            {
                string prefix = symbol != null && symbol.isJackpotSymbol ? "JACKPOT!!!" : "BIG WIN!";
                celebrationText.text = $"{prefix} +{payout:N0}";
            }

            if (_pulseRoutine != null) StopCoroutine(_pulseRoutine);
            _pulseRoutine = StartCoroutine(PulseReelsCoroutine(reels));

            if (_particleRoutine != null) StopCoroutine(_particleRoutine);
            _particleRoutine = StartCoroutine(SpawnAndAnimateParticlesCoroutine());
        }

        public void Hide()
        {
            if (_pulseRoutine != null)
            {
                StopCoroutine(_pulseRoutine);
                _pulseRoutine = null;
            }

            if (_particleRoutine != null)
            {
                StopCoroutine(_particleRoutine);
                _particleRoutine = null;
            }

            ClearParticles();

            if (bannerRoot != null)
            {
                bannerRoot.transform.localScale = Vector3.one;
                bannerRoot.SetActive(false);
            }
        }

        private IEnumerator PulseReelsCoroutine(ReelView[] reels)
        {
            if (reels == null) yield break;

            float elapsed = 0f;
            while (elapsed < pulseDuration)
            {
                elapsed += Time.deltaTime;
                float norm = elapsed / pulseDuration;
                float wave = Mathf.Sin(norm * Mathf.PI * 6f);
                float s = 1f + wave * 0.18f;
                Vector3 scale = new Vector3(s, s, 1f);

                if (bannerRoot != null)
                {
                    float popT = Mathf.Clamp01(elapsed / 0.25f);
                    float bannerScale = popT < 1f
                        ? Mathf.LerpUnclamped(0.45f, 1.12f, Mathf.Sin(popT * Mathf.PI * 0.5f))
                        : 1f + Mathf.Sin(norm * Mathf.PI * 4f) * 0.05f;
                    bannerRoot.transform.localScale = new Vector3(bannerScale, bannerScale, 1f);
                }

                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] != null && reels[i].CenterSlotTransform != null)
                    {
                        reels[i].CenterSlotTransform.localScale = scale;
                    }
                }

                yield return null;
            }

            if (bannerRoot != null) bannerRoot.transform.localScale = Vector3.one;

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null && reels[i].CenterSlotTransform != null)
                {
                    reels[i].CenterSlotTransform.localScale = Vector3.one;
                }
            }

            _pulseRoutine = null;
        }

        private IEnumerator SpawnAndAnimateParticlesCoroutine()
        {
            ClearParticles();
            RectTransform host = particleContainer != null ? particleContainer : (RectTransform)transform;

            SpawnBurst(host, 45);
            float burst2Timer = 0.22f;
            bool burst2Done = false;

            while (_particles.Count > 0 || !burst2Done)
            {
                float dt = Time.deltaTime;
                if (!burst2Done)
                {
                    burst2Timer -= dt;
                    if (burst2Timer <= 0f)
                    {
                        SpawnBurst(host, 35);
                        burst2Done = true;
                    }
                }

                for (int i = _particles.Count - 1; i >= 0; i--)
                {
                    UiParticle p = _particles[i];
                    p.Age += dt;

                    if (p.Age >= p.Lifetime)
                    {
                        if (p.Rect != null) Destroy(p.Rect.gameObject);
                        _particles.RemoveAt(i);
                        continue;
                    }

                    p.Velocity.y -= 980f * dt; // Gravity
                    p.Rect.anchoredPosition += p.Velocity * dt;
                    p.Rect.Rotate(0f, 0f, p.SpinSpeed * dt);

                    float t = p.Age / p.Lifetime;
                    float scale = p.StartScale * (1f - t * 0.65f);
                    p.Rect.localScale = new Vector3(scale, scale, 1f);

                    Color c = p.Image.color;
                    c.a = Mathf.Clamp01(1f - Mathf.Pow(t, 1.8f));
                    p.Image.color = c;

                    _particles[i] = p;
                }

                yield return null;
            }

            _particleRoutine = null;
        }

        private void SpawnBurst(RectTransform host, int count)
        {
            Color[] palette =
            {
                new Color(1f, 0.90f, 0.20f, 1f), // Gold
                new Color(1f, 0.62f, 0.12f, 1f), // Amber
                new Color(1f, 1f, 0.70f, 1f),    // Bright Sparkle
                new Color(1f, 0.35f, 0.25f, 1f)  // Ruby Accent
            };

            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("UiSparkle", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(host, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(Random.Range(-180f, 180f), Random.Range(-30f, 60f));
                float baseSize = Random.Range(16f, 34f);
                rt.sizeDelta = new Vector2(baseSize, baseSize);

                Image img = go.GetComponent<Image>();
                img.sprite = _sparkleSprite;
                img.color = palette[Random.Range(0, palette.Length)];
                img.raycastTarget = false;

                float angle = Random.Range(25f, 155f) * Mathf.Deg2Rad;
                float speed = Random.Range(360f, 820f);

                _particles.Add(new UiParticle
                {
                    Rect = rt,
                    Image = img,
                    Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed),
                    SpinSpeed = Random.Range(-240f, 240f),
                    Lifetime = Random.Range(0.85f, 1.45f),
                    Age = 0f,
                    StartScale = Random.Range(0.85f, 1.3f)
                });
            }
        }

        private void ClearParticles()
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                if (_particles[i].Rect != null) Destroy(_particles[i].Rect.gameObject);
            }

            _particles.Clear();
        }

        private static Sprite CreateCircleSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1.0f, dist));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
