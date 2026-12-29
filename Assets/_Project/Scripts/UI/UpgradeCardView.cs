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
        [SerializeField] private Image abilityBadgeBackground;

        [Header("Optional Preview")]
        [Tooltip("Optional card bound automatically on Start when testing in UI_Sandbox.")]
        [SerializeField] private UpgradeCardData previewCard;

        private UpgradeCardData _boundCard;
        private Action<UpgradeCardData> _onSelected;
        private Coroutine _popRoutine;

        private void OnDisable()
        {
            UiTweenJuice.StopTracked(this, ref _popRoutine);
            transform.localScale = Vector3.one;
        }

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

            AbilityBadgeStyleHelper.Apply(
                cardData.statType == UpgradeStatType.SpecialAbility ? cardData.specialAbilitySpec : null,
                cardData.isReservedPlaceholder,
                "+5 Classic Cans (Placeholder)",
                cardData.canColorTint,
                reservedBadgeText,
                ref abilityBadgeBackground,
                valueText,
                canAccentBar);
        }

        /// <summary>
        /// Plays a brief scale pop-in animation when the Draft panel opens.
        /// </summary>
        public void PlayPopIn(float delay = 0f)
        {
            UiTweenJuice.PlayPopIn(this, ref _popRoutine, transform, 0.86f, 1.05f, 0.2f, delay);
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
