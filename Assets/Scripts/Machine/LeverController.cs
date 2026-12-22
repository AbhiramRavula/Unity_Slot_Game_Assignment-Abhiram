using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Machine
{
    /// <summary>
    /// Animates the physical slot machine lever (slot-machine2 -> slot-machine3)
    /// and acts as a clickable trigger to initiate a spin.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(Button))]
    public class LeverController : MonoBehaviour
    {
        [Header("Lever Sprites")]
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;

        [Header("Timing")]
        [SerializeField] private float pullHoldDuration = 0.22f;

        private Image _image;
        private Button _button;
        private Coroutine _pullRoutine;

        public event Action OnLeverPulled;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleClick);

            if (leverUpSprite != null)
            {
                _image.sprite = leverUpSprite;
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(HandleClick);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (_button != null)
            {
                _button.interactable = interactable;
            }
        }

        public void PlayPullAnimation()
        {
            if (_pullRoutine != null)
            {
                StopCoroutine(_pullRoutine);
            }

            _pullRoutine = StartCoroutine(PullRoutine());
        }

        private void HandleClick()
        {
            OnLeverPulled?.Invoke();
        }

        private IEnumerator PullRoutine()
        {
            if (leverDownSprite != null)
            {
                _image.sprite = leverDownSprite;
            }

            yield return new WaitForSeconds(pullHoldDuration);

            if (leverUpSprite != null)
            {
                _image.sprite = leverUpSprite;
            }

            _pullRoutine = null;
        }
    }
}
