using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Reusable Yes/No modal dialog (using popup.png and Yes_No_Btn.png sprites)
    /// for out-of-credits refill prompts.
    /// </summary>
    public class ConfirmPopupView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private Action _onNo;

        public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

        private void Awake()
        {
            if (yesButton != null)
            {
                yesButton.onClick.AddListener(() =>
                {
                    Hide();
                    _onYes?.Invoke();
                });
            }

            if (noButton != null)
            {
                noButton.onClick.AddListener(() =>
                {
                    Hide();
                    _onNo?.Invoke();
                });
            }

            Hide();
        }

        public void Show(string message, Action onYes, Action onNo)
        {
            _onYes = onYes;
            _onNo = onNo;

            if (messageText != null) messageText.text = message;
            if (rootPanel != null) rootPanel.SetActive(true);
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }
    }
}
