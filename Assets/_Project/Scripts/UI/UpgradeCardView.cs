using System;
using MonsterKnight.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Displays a single <see cref="UpgradeCardData"/> option inside the Draft panel or UI sandbox.
    /// Shows title, stat bonus value, description, and the Monster can color/icon badge.
    /// </summary>
    public class UpgradeCardView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Outline cardOutline;
        [SerializeField] private Image canAccentBar;
        [SerializeField] private Image canIconImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text valueText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text reservedBadgeText;

        [Header("Optional Preview")]
        [Tooltip("Optional card bound automatically on Start when testing in UI_Sandbox.")]
        [SerializeField] private UpgradeCardData previewCard;

        private UpgradeCardData _boundCard;
        private Action<UpgradeCardData> _onSelected;

        private void Start()
        {
            if (_boundCard == null && previewCard != null)
            {
                Bind(previewCard, card => Debug.Log($"[UpgradeCardView] Clicked preview card: {card.cardTitle}", this));
            }
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleSelectClicked);
            }
        }

        /// <summary>
        /// Populates this card view with <paramref name="cardData"/> and registers the click callback.
        /// </summary>
        public void Bind(UpgradeCardData cardData, Action<UpgradeCardData> onSelected)
        {
            _boundCard = cardData;
            _onSelected = onSelected;

            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(HandleSelectClicked);
                selectButton.onClick.AddListener(HandleSelectClicked);
                selectButton.interactable = cardData != null;
            }

            if (cardData == null)
            {
                return;
            }

            if (titleText != null)
            {
                titleText.text = cardData.cardTitle;
            }

            if (valueText != null)
            {
                valueText.text = cardData.valueDisplayText;
                valueText.color = cardData.canColorTint;
            }

            if (descriptionText != null)
            {
                descriptionText.text = cardData.description;
            }

            if (canAccentBar != null)
            {
                canAccentBar.color = cardData.canColorTint;
            }

            if (cardOutline == null && cardBackground != null)
            {
                cardOutline = cardBackground.GetComponent<Outline>();
            }

            if (cardOutline != null)
            {
                Color c = cardData.canColorTint;
                cardOutline.effectColor = new Color(c.r, c.g, c.b, 0.82f);
            }

            if (canIconImage != null)
            {
                if (cardData.canIcon != null)
                {
                    canIconImage.sprite = cardData.canIcon;
                    canIconImage.color = Color.white;
                }
                else
                {
                    // Placeholder Monster can silhouette uses the exact STYLE_BIBLE color tint.
                    canIconImage.sprite = null;
                    canIconImage.color = cardData.canColorTint;
                }
            }

            if (reservedBadgeText != null)
            {
                reservedBadgeText.gameObject.SetActive(cardData.isReservedPlaceholder);
                if (cardData.isReservedPlaceholder)
                {
                    reservedBadgeText.text = "+5 Classic Cans (Placeholder)";
                }
            }
        }

        private void HandleSelectClicked()
        {
            if (_boundCard != null)
            {
                _onSelected?.Invoke(_boundCard);
            }
        }
    }
}
