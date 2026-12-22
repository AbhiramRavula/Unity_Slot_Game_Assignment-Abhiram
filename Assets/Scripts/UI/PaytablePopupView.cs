using System.Text;
using SlotGame.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Displays symbol payouts and bonus rules inside the popup.png modal.
    /// </summary>
    public class PaytablePopupView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text paytableBodyText;

        [Header("Optional Row Icons (Ordered to match PaytableConfig)")]
        [SerializeField] private Image[] symbolIcons;
        [SerializeField] private TMP_Text[] symbolLabels;

        public bool IsOpen => rootPanel != null && rootPanel.activeSelf;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }

            Hide();
        }

        public void Show(PaytableConfig config)
        {
            if (rootPanel != null) rootPanel.SetActive(true);
            if (config == null) return;

            for (int i = 0; i < config.symbols.Count; i++)
            {
                SymbolDefinition sym = config.symbols[i];
                if (sym == null) continue;

                if (symbolIcons != null && i < symbolIcons.Length && symbolIcons[i] != null)
                {
                    symbolIcons[i].sprite = sym.sprite;
                    symbolIcons[i].preserveAspect = true;
                }

                if (symbolLabels != null && i < symbolLabels.Length && symbolLabels[i] != null)
                {
                    symbolLabels[i].text = $"{sym.displayName} x3  →  {sym.threeOfAKindMultiplier}x BET";
                }
            }

            if (paytableBodyText != null)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("<b>WINNING RULES</b>");
                sb.AppendLine("Match 3 identical symbols on the center payline to win.");
                if (config.enableTwoOfAKindJackpotRespin)
                {
                    sb.AppendLine("• <b>Lucky 77 Bonus:</b> Two 7s on Reels 1 & 2 grant a FREE Reel 3 Respin!");
                }
                if (config.enableStreakMultiplier)
                {
                    sb.AppendLine($"• <b>Win Streak:</b> Consecutive wins multiply payouts up to {config.maxStreakMultiplier}x!");
                }

                paytableBodyText.text = sb.ToString();
            }
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }
    }
}
