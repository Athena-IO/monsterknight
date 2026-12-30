using System;
using MonsterKnight.Core;
using MonsterKnight.Economy;
using MonsterKnight.Match;
using MonsterKnight.Network;
using MonsterKnight.Player;
using MonsterKnight.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Displays active special ability badge (BURN / SLOW / LEECH / BREAK) and live status debuffs
    /// (Burn / Slow countdowns) on WaveHudUI and DuelHudUI (including opponent status in 1v1 PvP).
    /// </summary>
    public class StatusBadgeHud : MonoBehaviour
    {
        private static readonly Color MonsterDarkBg = new Color(0.051f, 0.059f, 0.055f, 0.92f);
        private static readonly Color BurnColor = new Color(1f, 0.3529f, 0.1216f, 1f);
        private static readonly Color SlowColor = new Color(0.2f, 0.8392f, 1f, 1f);
        private static readonly Color LifestealColor = new Color(0f, 1f, 0.5333f, 1f);
        private static readonly Color ShieldBreakColor = new Color(0.6157f, 0.3059f, 0.8667f, 1f);

        private static SpecialAbilityType _sharedAbilityType = SpecialAbilityType.None;
        private static SpecialAbilitySpec _sharedAbilitySpec;
        private static event Action OnSharedStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _sharedAbilityType = SpecialAbilityType.None;
            _sharedAbilitySpec = null;
            OnSharedStateChanged = null;
        }

        [Header("Layout Target")]
        [SerializeField] private RectTransform badgeParent;
        [SerializeField] private Vector2 selfAnchorPosition = new Vector2(32f, -138f);
        [SerializeField] private bool showOpponentStatus = false;
        [SerializeField] private Vector2 opponentAnchorPosition = new Vector2(-28f, -78f);
        [SerializeField] private Sprite defaultAbilityIcon;

        [Header("Optional Gameplay Auto-Bind")]
        [SerializeField] private PlayerUpgradeReceiver upgradeReceiver;
        [SerializeField] private ShopTransactionController shopController;
        [SerializeField] private NetworkMatchManager matchManager;

        private sealed class BadgeChip
        {
            public GameObject Root;
            public Image Background;
            public Outline Border;
            public Image Icon;
            public Text Label;
            public SpecialAbilityType ActiveType;
            public float RemainingSeconds;
            public bool Timed;
        }

        private BadgeChip _abilityChip;
        private BadgeChip _selfStatusChip;
        private BadgeChip _opponentStatusChip;
        private bool _subscribed;

        public SpecialAbilityType DisplayedAbility => _abilityChip != null && _abilityChip.Root.activeSelf ? _abilityChip.ActiveType : SpecialAbilityType.None;

        /// <summary>
        /// Broadcasts the player's unlocked special ability to all active StatusBadgeHud instances.
        /// </summary>
        public static void BroadcastActiveAbility(SpecialAbilitySpec spec)
        {
            _sharedAbilitySpec = spec;
            _sharedAbilityType = spec != null ? spec.abilityType : SpecialAbilityType.None;
            OnSharedStateChanged?.Invoke();
        }

        /// <summary>
        /// Broadcasts the player's unlocked special ability by enum type.
        /// </summary>
        public static void BroadcastActiveAbility(SpecialAbilityType type)
        {
            _sharedAbilitySpec = null;
            _sharedAbilityType = type;
            OnSharedStateChanged?.Invoke();
        }

        /// <summary>
        /// Clears shared active ability state (e.g. on Rematch or match restart).
        /// </summary>
        public static void ResetSharedAbility()
        {
            _sharedAbilitySpec = null;
            _sharedAbilityType = SpecialAbilityType.None;
            OnSharedStateChanged?.Invoke();
        }

        private void Awake()
        {
            EnsureBadgesCreated();
        }

        private void OnEnable()
        {
            OnSharedStateChanged += SyncAbilityFromSharedState;
            SubscribeSources();
            SyncAbilityFromSharedState();
        }

        private void OnDisable()
        {
            OnSharedStateChanged -= SyncAbilityFromSharedState;
            UnsubscribeSources();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            TickTimedChip(_selfStatusChip, dt);
            TickTimedChip(_opponentStatusChip, dt);
        }

        /// <summary>
        /// Sets the active special ability badge on this HUD (and stores it as shared match state).
        /// </summary>
        public void SetActiveAbility(SpecialAbilitySpec spec)
        {
            EnsureBadgesCreated();
            BroadcastActiveAbility(spec);
        }

        /// <summary>
        /// Sets the active special ability badge on this HUD by type.
        /// </summary>
        public void SetActiveAbility(SpecialAbilityType type)
        {
            EnsureBadgesCreated();
            BroadcastActiveAbility(type);
        }

        /// <summary>
        /// Shows or clears a timed status debuff (Burn / Slow) on the local player.
        /// </summary>
        public void SetSelfStatus(SpecialAbilityType statusType, float durationSeconds)
        {
            EnsureBadgesCreated();
            ApplyTimedChip(_selfStatusChip, statusType, durationSeconds);
        }

        /// <summary>
        /// Shows or clears a timed status debuff (Burn / Slow) on the opponent (DuelHudUI).
        /// </summary>
        public void SetOpponentStatus(SpecialAbilityType statusType, float durationSeconds)
        {
            if (!showOpponentStatus)
            {
                return;
            }

            EnsureBadgesCreated();
            ApplyTimedChip(_opponentStatusChip, statusType, durationSeconds);
        }

        /// <summary>
        /// Clears all displayed ability and debuff badges.
        /// </summary>
        public void ClearAll()
        {
            ResetSharedAbility();
            ApplyTimedChip(_selfStatusChip, SpecialAbilityType.None, 0f);
            ApplyTimedChip(_opponentStatusChip, SpecialAbilityType.None, 0f);
        }

        private void SyncAbilityFromSharedState()
        {
            if (_abilityChip == null)
            {
                return;
            }

            if (_sharedAbilityType == SpecialAbilityType.None)
            {
                _abilityChip.ActiveType = SpecialAbilityType.None;
                _abilityChip.Root.SetActive(false);
                return;
            }

            Color accent = ResolveColor(_sharedAbilityType, _sharedAbilitySpec);
            string tag = ResolveTag(_sharedAbilityType, _sharedAbilitySpec);
            Sprite icon = _sharedAbilitySpec != null && _sharedAbilitySpec.icon != null
                ? _sharedAbilitySpec.icon
                : defaultAbilityIcon;

            _abilityChip.ActiveType = _sharedAbilityType;
            _abilityChip.Root.SetActive(true);
            _abilityChip.Border.effectColor = new Color(accent.r, accent.g, accent.b, 0.85f);
            _abilityChip.Label.text = tag;
            _abilityChip.Label.color = accent;

            if (_abilityChip.Icon != null)
            {
                _abilityChip.Icon.gameObject.SetActive(icon != null);
                _abilityChip.Icon.sprite = icon;
                _abilityChip.Icon.color = Color.white;
            }
        }

        private static void ApplyTimedChip(BadgeChip chip, SpecialAbilityType statusType, float durationSeconds)
        {
            if (chip == null)
            {
                return;
            }

            if (statusType == SpecialAbilityType.None || durationSeconds <= 0f)
            {
                chip.ActiveType = SpecialAbilityType.None;
                chip.RemainingSeconds = 0f;
                chip.Root.SetActive(false);
                return;
            }

            Color accent = ResolveColor(statusType, null);
            chip.ActiveType = statusType;
            chip.RemainingSeconds = durationSeconds;
            chip.Timed = true;
            chip.Root.SetActive(true);
            chip.Border.effectColor = new Color(accent.r, accent.g, accent.b, 0.9f);
            chip.Label.color = accent;
            UpdateChipTimerText(chip);
        }

        private static void TickTimedChip(BadgeChip chip, float dt)
        {
            if (chip == null || !chip.Timed || !chip.Root.activeSelf)
            {
                return;
            }

            chip.RemainingSeconds -= dt;
            if (chip.RemainingSeconds <= 0f)
            {
                chip.RemainingSeconds = 0f;
                chip.ActiveType = SpecialAbilityType.None;
                chip.Root.SetActive(false);
                return;
            }

            UpdateChipTimerText(chip);
        }

        private static void UpdateChipTimerText(BadgeChip chip)
        {
            if (chip == null || chip.Label == null)
            {
                return;
            }

            string tag = ResolveTag(chip.ActiveType, null);
            chip.Label.text = $"{tag} {chip.RemainingSeconds:0.0}s";
        }

        private void HandleUpgradeCardPicked(UpgradeCardData card)
        {
            if (card != null && card.statType == UpgradeStatType.SpecialAbility && card.specialAbilitySpec != null)
            {
                SetActiveAbility(card.specialAbilitySpec);
            }
        }

        private void HandleShopAbilityPurchased(ShopItemData item)
        {
            if (item != null && item.statType == UpgradeStatType.SpecialAbility && item.specialAbilitySpec != null)
            {
                SetActiveAbility(item.specialAbilitySpec);
            }
        }

        private void HandleMatchPhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.Lobby)
            {
                ClearAll();
            }
        }

        private void SubscribeSources()
        {
            if (_subscribed)
            {
                return;
            }

            if (upgradeReceiver == null)
            {
                upgradeReceiver = FindAnyObjectByType<PlayerUpgradeReceiver>(FindObjectsInactive.Include);
            }

            if (shopController == null)
            {
                shopController = FindAnyObjectByType<ShopTransactionController>(FindObjectsInactive.Include);
            }

            if (matchManager == null)
            {
                matchManager = FindAnyObjectByType<NetworkMatchManager>(FindObjectsInactive.Include);
            }

            if (upgradeReceiver != null)
            {
                upgradeReceiver.OnSpecialAbilityCardPicked += HandleUpgradeCardPicked;
            }

            if (shopController != null)
            {
                shopController.OnSpecialAbilityPurchased += HandleShopAbilityPurchased;
            }

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandleMatchPhaseChanged;
            }

            _subscribed = true;
        }

        private void UnsubscribeSources()
        {
            if (!_subscribed)
            {
                return;
            }

            if (upgradeReceiver != null)
            {
                upgradeReceiver.OnSpecialAbilityCardPicked -= HandleUpgradeCardPicked;
            }

            if (shopController != null)
            {
                shopController.OnSpecialAbilityPurchased -= HandleShopAbilityPurchased;
            }

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
            }

            _subscribed = false;
        }

        private void EnsureBadgesCreated()
        {
            if (_abilityChip != null)
            {
                return;
            }

            RectTransform parent = badgeParent != null ? badgeParent : transform as RectTransform;
            if (parent == null)
            {
                return;
            }

            _abilityChip = CreateChip(
                "StatusAbilityBadge",
                parent,
                new Vector2(0f, 1f),
                selfAnchorPosition,
                new Vector2(126f, 30f),
                includeIcon: true);

            _selfStatusChip = CreateChip(
                "StatusSelfDebuffBadge",
                parent,
                new Vector2(0f, 1f),
                selfAnchorPosition + new Vector2(134f, 0f),
                new Vector2(118f, 30f),
                includeIcon: false);

            if (showOpponentStatus)
            {
                _opponentStatusChip = CreateChip(
                    "StatusOpponentDebuffBadge",
                    parent,
                    new Vector2(1f, 1f),
                    opponentAnchorPosition,
                    new Vector2(124f, 30f),
                    includeIcon: false);
            }
        }

        private BadgeChip CreateChip(
            string name,
            RectTransform parent,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            bool includeIcon)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            GameObject go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);

            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.color = MonsterDarkBg;
            bg.raycastTarget = false;

            Outline border = go.AddComponent<Outline>();
            border.effectDistance = new Vector2(1.5f, -1.5f);

            Image iconImg = null;
            if (includeIcon)
            {
                GameObject iconGo = new GameObject("Icon");
                iconGo.layer = go.layer;
                iconGo.transform.SetParent(go.transform, false);

                RectTransform iconRect = iconGo.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(6f, 0f);
                iconRect.sizeDelta = new Vector2(20f, 20f);

                iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.sprite = defaultAbilityIcon;
            }

            GameObject textGo = new GameObject("Label");
            textGo.layer = go.layer;
            textGo.transform.SetParent(go.transform, false);

            RectTransform textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(includeIcon ? 28f : 8f, 0f);
            textRect.offsetMax = new Vector2(-8f, 0f);

            Text label = textGo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 13;
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 14;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;

            Shadow shadow = textGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -1.5f);

            go.SetActive(false);
            return new BadgeChip
            {
                Root = go,
                Background = bg,
                Border = border,
                Icon = iconImg,
                Label = label
            };
        }

        private static string ResolveTag(SpecialAbilityType type, SpecialAbilitySpec spec)
        {
            if (spec != null && !string.IsNullOrWhiteSpace(spec.shortBadge))
            {
                return spec.shortBadge.Trim().ToUpperInvariant();
            }

            return type switch
            {
                SpecialAbilityType.Burn => "BURN",
                SpecialAbilityType.Slow => "SLOW",
                SpecialAbilityType.Lifesteal => "LEECH",
                SpecialAbilityType.ShieldBreaker => "BREAK",
                _ => string.Empty
            };
        }

        private static Color ResolveColor(SpecialAbilityType type, SpecialAbilitySpec spec)
        {
            if (spec != null)
            {
                return spec.accentColor;
            }

            return type switch
            {
                SpecialAbilityType.Burn => BurnColor,
                SpecialAbilityType.Slow => SlowColor,
                SpecialAbilityType.Lifesteal => LifestealColor,
                SpecialAbilityType.ShieldBreaker => ShieldBreakColor,
                _ => Color.white
            };
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Show Burn + Slow Duel Preview")]
        private void DebugPreviewBurnAndSlow()
        {
            SetActiveAbility(SpecialAbilityType.Burn);
            SetSelfStatus(SpecialAbilityType.Slow, 2.0f);
            SetOpponentStatus(SpecialAbilityType.Burn, 2.0f);
            Debug.Log("[StatusBadgeHud] Preview active: Ability=BURN, Self=SLOW 2.0s, Opponent=BURN 2.0s", this);
        }

        [ContextMenu("Test/Cycle Active Ability")]
        private void DebugCycleAbility()
        {
            SpecialAbilityType next = (SpecialAbilityType)(((int)_sharedAbilityType % 4) + 1);
            SetActiveAbility(next);
            Debug.Log($"[StatusBadgeHud] Cycled Active Ability -> {next}", this);
        }

        [ContextMenu("Test/Clear All Badges")]
        private void DebugClearAll() => ClearAll();
#endif
    }
}
