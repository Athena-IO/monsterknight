using System;
using MonsterKnight.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Pre-duel Shop overlay displaying the 5 Monster can upgrade items, current Classic Cans balance,
    /// and the READY FOR DUEL button. Decoupled from wallet/stats mutation via events.
    /// </summary>
    public class ShopPanelUI : MonoBehaviour
    {
        [Header("Panel & Header")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text balanceText;
        [SerializeField] private Button readyButton;
        [SerializeField] private Text readyButtonLabel;

        [Header("Catalog & Slots")]
        [SerializeField] private ShopItemData[] shopItems;
        [SerializeField] private ShopItemView[] itemSlots = new ShopItemView[5];

        [Header("Sandbox Preview")]
        [SerializeField] private bool showPreviewOnStart = true;
        [SerializeField, Min(0)] private int previewCans = 20;

        public event Action<ShopItemData> OnItemBuyRequested;
        public event Action OnReadyClicked;

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;

        private bool _readyClicked;
        private bool _hasBeenExplicitlyToggled;
        private Func<ShopItemData, int> _lastStockLookup;
        private int _lastCans;

        private void Awake()
        {
            if ((itemSlots == null || itemSlots.Length == 0 || HasNullSlot()) && panelRoot != null)
            {
                itemSlots = panelRoot.GetComponentsInChildren<ShopItemView>(true);
                Array.Sort(itemSlots, (a, b) =>
                {
                    float ax = a != null ? ((RectTransform)a.transform).anchoredPosition.x : 0f;
                    float bx = b != null ? ((RectTransform)b.transform).anchoredPosition.x : 0f;
                    return ax.CompareTo(bx);
                });
            }

            if (readyButton != null)
            {
                readyButton.onClick.RemoveListener(HandleReadyClicked);
                readyButton.onClick.AddListener(HandleReadyClicked);
            }
        }

        private void Start()
        {
            if (_hasBeenExplicitlyToggled)
            {
                return;
            }

            if (showPreviewOnStart)
            {
                ShowShop(previewCans);
            }
            else
            {
                HideShop();
            }
        }

        private void OnDestroy()
        {
            if (readyButton != null)
            {
                readyButton.onClick.RemoveListener(HandleReadyClicked);
            }
        }

        /// <summary>
        /// Replaces the catalog array before opening the shop.
        /// </summary>
        public void SetShopItems(ShopItemData[] items)
        {
            shopItems = items;
        }

        /// <summary>
        /// Opens the pre-duel Shop overlay and binds all item slots using current balance and stock lookup.
        /// </summary>
        public void ShowShop(int currentCans, Func<ShopItemData, int> getRemainingStock = null)
        {
            _hasBeenExplicitlyToggled = true;
            _readyClicked = false;
            _lastCans = Mathf.Max(0, currentCans);
            _lastStockLookup = getRemainingStock;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (readyButton != null)
            {
                readyButton.interactable = true;
            }

            if (readyButtonLabel != null)
            {
                readyButtonLabel.text = "READY FOR DUEL";
            }

            UpdateBalanceLabel(_lastCans);

            int slotCount = itemSlots != null ? itemSlots.Length : 0;
            int itemCount = shopItems != null ? shopItems.Length : 0;

            for (int i = 0; i < slotCount; i++)
            {
                ShopItemView slot = itemSlots[i];
                if (slot == null)
                {
                    continue;
                }

                if (i < itemCount && shopItems[i] != null)
                {
                    ShopItemData item = shopItems[i];
                    int stock = ResolveStock(item, getRemainingStock);
                    slot.gameObject.SetActive(true);
                    slot.Bind(item, _lastCans, stock, HandleBuyRequested);
                }
                else
                {
                    slot.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Refreshes the balance text and Buy button states for all visible items after a purchase.
        /// </summary>
        public void RefreshAll(int currentCans, Func<ShopItemData, int> getRemainingStock = null)
        {
            _lastCans = Mathf.Max(0, currentCans);
            if (getRemainingStock != null)
            {
                _lastStockLookup = getRemainingStock;
            }

            UpdateBalanceLabel(_lastCans);

            if (itemSlots == null)
            {
                return;
            }

            for (int i = 0; i < itemSlots.Length; i++)
            {
                ShopItemView slot = itemSlots[i];
                if (slot == null || !slot.gameObject.activeSelf || slot.BoundItem == null)
                {
                    continue;
                }

                int stock = ResolveStock(slot.BoundItem, _lastStockLookup);
                slot.RefreshState(_lastCans, stock);
            }
        }

        /// <summary>
        /// Hides the shop overlay.
        /// </summary>
        public void HideShop()
        {
            _hasBeenExplicitlyToggled = true;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleBuyRequested(ShopItemData item)
        {
            if (item == null || _readyClicked)
            {
                return;
            }

            Debug.Log($"[ShopPanelUI] OnItemBuyRequested: {item.itemTitle} ({item.classicCanCost} Cans)", this);
            OnItemBuyRequested?.Invoke(item);
        }

        private void HandleReadyClicked()
        {
            if (_readyClicked)
            {
                return;
            }

            _readyClicked = true;
            UiSfxPlayer.Instance?.PlayCardPick();
            if (readyButton != null)
            {
                readyButton.interactable = false;
            }

            if (readyButtonLabel != null)
            {
                readyButtonLabel.text = "READY!";
            }

            Debug.Log("[ShopPanelUI] OnReadyClicked: Player is ready for Duel.", this);
            OnReadyClicked?.Invoke();
        }

        private void UpdateBalanceLabel(int cans)
        {
            if (balanceText != null)
            {
                balanceText.text = $"Classic Cans: {Mathf.Max(0, cans)}";
            }
        }

        private static int ResolveStock(ShopItemData item, Func<ShopItemData, int> lookup)
        {
            if (item == null)
            {
                return 0;
            }

            return lookup != null ? Mathf.Max(0, lookup(item)) : item.maxPurchasesPerMatch;
        }

        private bool HasNullSlot()
        {
            for (int i = 0; i < itemSlots.Length; i++)
            {
                if (itemSlots[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Show Shop (20 Cans)")]
        private void DebugShowWithTwentyCans()
        {
            ShowShop(20);
        }

        [ContextMenu("Test/Show Shop (5 Cans - Low Balance)")]
        private void DebugShowWithFiveCans()
        {
            ShowShop(5);
        }

        [ContextMenu("Test/Hide Shop")]
        private void DebugHideShop()
        {
            HideShop();
        }
#endif
    }
}
