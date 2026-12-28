using System;
using System.Collections.Generic;
using MonsterKnight.Player;
using MonsterKnight.UI;
using MonsterKnight.Upgrades;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Owns all pre-duel Shop purchase validation, stock tracking, Classic Can spending,
    /// and stat application onto <see cref="RuntimePlayerStats"/>. Keeps Shop UI decoupled from economy logic.
    /// </summary>
    public class ShopTransactionController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private CurrencyWallet currencyWallet;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private ShopPanelUI shopPanelUI;

        [Header("Optional Sandbox Auto-Open")]
        [Tooltip("If enabled, opens ShopPanelUI with CurrencyWallet's balance on Start for isolated testing.")]
        [SerializeField] private bool openShopOnStart = false;

        private readonly Dictionary<ShopItemData, int> _purchaseCounts = new Dictionary<ShopItemData, int>();
        private bool _isSubscribed;

        public event Action<ShopItemData> OnItemPurchased;
        public event Action<ShopItemData> OnSpecialAbilityPurchased;
        public event Action<ShopItemData> OnPurchaseFailed;

        private void Awake()
        {
            if (runtimeStats == null && currencyWallet != null)
            {
                runtimeStats = currencyWallet.GetComponent<RuntimePlayerStats>()
                    ?? currencyWallet.GetComponentInParent<RuntimePlayerStats>();
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            if (openShopOnStart)
            {
                OpenShop();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>
        /// Binds runtime wallet, player stats, and Shop UI references (used when networked player spawns).
        /// </summary>
        public void BindReferences(CurrencyWallet wallet, RuntimePlayerStats stats, ShopPanelUI panel)
        {
            Unsubscribe();

            currencyWallet = wallet;
            runtimeStats = stats;
            shopPanelUI = panel;

            if (isActiveAndEnabled)
            {
                Subscribe();
            }

            RefreshShopUiIfOpen();
        }

        /// <summary>
        /// Opens the shop UI populated with the player's real Classic Cans and per-match stock.
        /// </summary>
        public void OpenShop()
        {
            if (shopPanelUI == null)
            {
                Debug.LogWarning("[ShopTransactionController] Missing ShopPanelUI reference.", this);
                return;
            }

            int currentCans = currencyWallet != null ? currencyWallet.ClassicCans : 0;
            shopPanelUI.ShowShop(currentCans, GetRemainingStock);
        }

        /// <summary>
        /// Returns how many times <paramref name="item"/> has been bought in the current match.
        /// </summary>
        public int GetPurchaseCount(ShopItemData item)
        {
            if (item == null)
            {
                return 0;
            }

            return _purchaseCounts.TryGetValue(item, out int count) ? count : 0;
        }

        /// <summary>
        /// Returns remaining purchase stock for <paramref name="item"/> in the current match.
        /// </summary>
        public int GetRemainingStock(ShopItemData item)
        {
            if (item == null)
            {
                return 0;
            }

            return Mathf.Max(0, item.maxPurchasesPerMatch - GetPurchaseCount(item));
        }

        /// <summary>
        /// Returns true if the player has enough cans and remaining stock to buy <paramref name="item"/>.
        /// </summary>
        public bool CanPurchase(ShopItemData item)
        {
            if (item == null || currencyWallet == null)
            {
                return false;
            }

            return GetRemainingStock(item) > 0 && currencyWallet.ClassicCans >= item.classicCanCost;
        }

        /// <summary>
        /// Attempts to validate stock, spend Classic Cans, and apply the item's upgrade effect.
        /// </summary>
        public bool TryPurchase(ShopItemData item)
        {
            if (item == null || currencyWallet == null)
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
                OnPurchaseFailed?.Invoke(item);
                return false;
            }

            if (GetRemainingStock(item) <= 0)
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
                OnPurchaseFailed?.Invoke(item);
                return false;
            }

            if (!currencyWallet.TrySpend(item.classicCanCost))
            {
                UiSfxPlayer.Instance?.PlayErrorBuzz();
                OnPurchaseFailed?.Invoke(item);
                return false;
            }

            _purchaseCounts[item] = GetPurchaseCount(item) + 1;
            ApplyItemEffect(item);
            RefreshShopUiIfOpen();
            UiSfxPlayer.Instance?.PlayShopBuy();

            Debug.Log(
                $"[ShopTransactionController] Purchased {item.itemTitle} (-{item.classicCanCost} Cans). " +
                $"Remaining Cans = {currencyWallet.ClassicCans}, Stock = {GetRemainingStock(item)}",
                this);

            OnItemPurchased?.Invoke(item);
            return true;
        }

        /// <summary>
        /// Resets all per-match item purchase counts (called on Rematch / Restart).
        /// </summary>
        public void ResetShopStock()
        {
            _purchaseCounts.Clear();
            RefreshShopUiIfOpen();
        }

        private void ApplyItemEffect(ShopItemData item)
        {
            if (item.statType == UpgradeStatType.SpecialAbility)
            {
                OnSpecialAbilityPurchased?.Invoke(item);
                return;
            }

            if (runtimeStats == null)
            {
                Debug.LogWarning($"[ShopTransactionController] Missing RuntimePlayerStats reference; {item.itemTitle} upgrade was not applied.", this);
                return;
            }

            switch (item.statType)
            {
                case UpgradeStatType.MaxHealth:
                    runtimeStats.AddMaxHp(item.upgradeAmount);
                    Debug.Log($"[ShopTransactionController] MaxHp increased by +{item.upgradeAmount} -> RuntimeMaxHp = {runtimeStats.MaxHp}", this);
                    break;

                case UpgradeStatType.AttackDamage:
                    runtimeStats.AddAttackDamage(item.upgradeAmount);
                    break;

                case UpgradeStatType.AttackSpeed:
                    runtimeStats.AddAttackSpeed(item.upgradeAmount);
                    break;

                case UpgradeStatType.MoveSpeed:
                    runtimeStats.AddMoveSpeed(item.upgradeAmount);
                    break;
            }
        }

        private void Subscribe()
        {
            if (_isSubscribed)
            {
                return;
            }

            if (shopPanelUI != null)
            {
                shopPanelUI.OnItemBuyRequested += HandleBuyRequested;
            }

            if (currencyWallet != null)
            {
                currencyWallet.OnChanged += HandleWalletChanged;
            }

            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (shopPanelUI != null)
            {
                shopPanelUI.OnItemBuyRequested -= HandleBuyRequested;
            }

            if (currencyWallet != null)
            {
                currencyWallet.OnChanged -= HandleWalletChanged;
            }

            _isSubscribed = false;
        }

        private void HandleBuyRequested(ShopItemData item)
        {
            TryPurchase(item);
        }

        private void HandleWalletChanged(int _)
        {
            RefreshShopUiIfOpen();
        }

        private void RefreshShopUiIfOpen()
        {
            if (shopPanelUI != null && shopPanelUI.IsVisible && currencyWallet != null)
            {
                shopPanelUI.RefreshAll(currencyWallet.ClassicCans, GetRemainingStock);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Open Shop (Use Wallet Balance)")]
        private void DebugOpenShop()
        {
            OpenShop();
        }

        [ContextMenu("Test/Reset Shop Stock")]
        private void DebugResetShopStock()
        {
            ResetShopStock();
        }
#endif
    }
}
