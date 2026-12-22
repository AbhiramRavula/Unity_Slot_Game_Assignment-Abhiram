using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>
    /// Centralized audio controller for slot machine sound effects with mute support.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioFeedbackController : MonoBehaviour
    {
        [Header("Sound Clips")]
        [SerializeField] private AudioClip leverPullClip;
        [SerializeField] private AudioClip reelTickClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winFanfareClip;
        [SerializeField] private AudioClip respinChimeClip;

        [Header("Volume")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 1.0f;

        private AudioSource _source;
        private bool _isMuted;

        public bool IsMuted => _isMuted;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.volume = 1.0f;
        }

        public void ToggleMute()
        {
            _isMuted = !_isMuted;
            _source.mute = _isMuted;
        }

        public void PlayLeverPull() => PlayOneShot(leverPullClip, 1.0f);
        public void PlayReelTick() => PlayOneShot(reelTickClip, 0.65f);
        public void PlayReelStop() => PlayOneShot(reelStopClip, 1.0f);
        public void PlayWinFanfare() => PlayOneShot(winFanfareClip, 1.0f);
        public void PlayRespinChime() => PlayOneShot(respinChimeClip, 1.0f);

        private void PlayOneShot(AudioClip clip, float scale)
        {
            if (_isMuted || clip == null || _source == null) return;
            _source.PlayOneShot(clip, masterVolume * scale);
        }
    }
}
