using System;
using MonsterKnight.Economy;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Displays a single pre-duel <see cref="ShopItemData"/> entry with Classic Green can price,
    /// remaining stock, and Buy button state (Affordable / CannotAfford / SoldOut).
    /// </summary>
    public class ShopItemView : MonoBehaviour, IPointerClickHandler
    {
        [Header("Card Visuals")]
        [SerializeField] private Image cardBackground;
        [SerializeField] private Outline cardOutline;
        [SerializeField] private Image canAccentBar;
        [SerializeField] private Image canIconImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text valueText;
        [SerializeField] private Text stockText;
        [SerializeField] private Text reservedBadgeText;

        [Header("Price & Buy Button")]
        [SerializeField] private Image priceCanIconImage;
        [SerializeField] private Text priceText;
        [SerializeField] private Button buyButton;
        [SerializeField] private Image buyButtonBackground;
        [SerializeField] private Text buyButtonLabel;

        [Header("State Colors")]
        [SerializeField] private Color affordableButtonColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color affordableLabelColor = new Color(0.06f, 0.09f, 0.12f, 1f);
        [SerializeField] private Color disabledButtonColor = new Color(0.22f, 0.25f, 0.30f, 1f);
        [SerializeField] private Color disabledLabelColor = new Color(0.68f, 0.72f, 0.78f, 1f);
        [SerializeField] private Color affordablePriceColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color insufficientPriceColor = new Color(0.95f, 0.32f, 0.36f, 1f);

        [Header("Optional Preview")]
        [SerializeField] private ShopItemData previewItem;
        [SerializeField, Min(0)] private int previewCans = 10;
        [SerializeField, Min(0)] private int previewRemainingStock = 3;

        private ShopItemData _boundItem;
        private Action<ShopItemData> _onBuyClicked;
        private int _lastKnownCans;
        private int _lastRemainingStock;

        public ShopItemData BoundItem => _boundItem;
        public bool IsBuyInteractable => buyButton != null && buyButton.interactable;

        private void Start()
        {
            if (_boundItem == null && previewItem != null)
            {
                Bind(
                    previewItem,
                    previewCans,
                    previewRemainingStock,
                    item => Debug.Log($"[ShopItemView] Buy clicked: {item.itemTitle} ({item.classicCanCost} Cans)", this));
            }
        }

        private void OnDestroy()
        {
            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleBuyClicked);
            }
        }

        /// <summary>
        /// Populates the shop card with <paramref name="itemData"/> and refreshes button interactivity.
        /// </summary>
        public void Bind(ShopItemData itemData, int currentCans, int remainingStock, Action<ShopItemData> onBuyClicked)
        {
            _boundItem = itemData;
            _onBuyClicked = onBuyClicked;

            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleBuyClicked);
                buyButton.onClick.AddListener(HandleBuyClicked);
            }

            if (itemData == null)
            {
                if (buyButton != null)
                {
                    buyButton.interactable = false;
                }
                return;
            }

            if (titleText != null)
            {
                titleText.text = itemData.itemTitle;
            }

            if (valueText != null)
            {
                valueText.text = itemData.valueDisplayText;
                valueText.color = itemData.canColorTint;
            }

            if (canAccentBar != null)
            {
                canAccentBar.color = itemData.canColorTint;
            }

            if (cardOutline == null && cardBackground != null)
            {
                cardOutline = cardBackground.GetComponent<Outline>();
            }

            if (cardOutline != null)
            {
                Color c = itemData.canColorTint;
                cardOutline.effectColor = new Color(c.r, c.g, c.b, 0.82f);
            }

            if (canIconImage != null)
            {
                Sprite chosenSprite = itemData.canIcon != null ? itemData.canIcon : itemData.itemIcon;
                if (chosenSprite != null)
                {
                    canIconImage.sprite = chosenSprite;
                    canIconImage.color = Color.white;
                }
                else
                {
                    canIconImage.sprite = null;
                    canIconImage.color = itemData.canColorTint;
                }
            }

            if (reservedBadgeText != null)
            {
                reservedBadgeText.gameObject.SetActive(itemData.isReservedPlaceholder);
                if (itemData.isReservedPlaceholder)
                {
                    reservedBadgeText.text = "Placeholder (TBD)";
                }
            }

            if (priceCanIconImage != null)
            {
                priceCanIconImage.color = priceCanIconImage.sprite != null ? Color.white : affordablePriceColor;
            }

            if (priceText != null)
            {
                priceText.text = $"{itemData.classicCanCost} Cans";
            }

            RefreshState(currentCans, remainingStock);
        }

        /// <summary>
        /// Updates stock label, price color, and Buy button state based on wallet balance and remaining stock.
        /// </summary>
        public void RefreshState(int currentCans, int remainingStock)
        {
            _lastKnownCans = Mathf.Max(0, currentCans);
            _lastRemainingStock = Mathf.Max(0, remainingStock);

            if (_boundItem == null)
            {
                if (buyButton != null)
                {
                    buyButton.interactable = false;
                }
                return;
            }

            bool isSoldOut = _lastRemainingStock <= 0;
            bool canAfford = !isSoldOut && _lastKnownCans >= _boundItem.classicCanCost;

            if (stockText != null)
            {
                stockText.text = isSoldOut ? "Sold Out" : $"Stock: {_lastRemainingStock}";
            }

            if (priceText != null)
            {
                priceText.color = (isSoldOut || canAfford) ? affordablePriceColor : insufficientPriceColor;
            }

            if (buyButton != null)
            {
                buyButton.interactable = canAfford;
            }

            if (buyButtonBackground != null)
            {
                buyButtonBackground.color = canAfford ? affordableButtonColor : disabledButtonColor;
            }

            if (buyButtonLabel != null)
            {
                buyButtonLabel.color = canAfford ? affordableLabelColor : disabledLabelColor;
                if (isSoldOut)
                {
                    buyButtonLabel.text = "SOLD OUT";
                }
                else if (canAfford)
                {
                    buyButtonLabel.text = "BUY";
                }
                else
                {
                    int missing = _boundItem.classicCanCost - _lastKnownCans;
                    buyButtonLabel.text = $"NEED {missing}";
                }
            }
        }

        private void HandleBuyClicked()
        {
            if (_boundItem != null && IsBuyInteractable)
            {
                _onBuyClicked?.Invoke(_boundItem);
            }
            else
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
            }
        }

        /// <summary>
        /// Plays an error buzz when the player clicks the disabled Buy button (insufficient cans / sold out).
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (buyButton == null || buyButton.interactable || eventData == null)
            {
                return;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)buyButton.transform,
                eventData.position,
                eventData.pressEventCamera))
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/State - Affordable (10 Cans, 1 Stock)")]
        private void DebugSetAffordable()
        {
            RefreshState(10, 1);
            Debug.Log($"[ShopItemView] Affordable test -> interactable={IsBuyInteractable}", this);
        }

        [ContextMenu("Test/State - Cannot Afford (5 Cans, 1 Stock)")]
        private void DebugSetCannotAfford()
        {
            RefreshState(5, 1);
            Debug.Log($"[ShopItemView] CannotAfford test -> interactable={IsBuyInteractable}", this);
        }

        [ContextMenu("Test/State - Sold Out (20 Cans, 0 Stock)")]
        private void DebugSetSoldOut()
        {
            RefreshState(20, 0);
            Debug.Log($"[ShopItemView] SoldOut test -> interactable={IsBuyInteractable}", this);
        }
#endif
    }
}
