using System;
using System.Collections.Generic;
using MonsterKnight.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Self-contained post-wave 1-of-3 random upgrade card overlay.
    /// Draws 3 distinct cards from UpgradeCardCatalog (Max Health, Attack Power, Attack Speed, Move Speed),
    /// renders each card's image centered with clear stat/effect text beneath it, and notifies the caller
    /// on click without pausing Time.timeScale (multiplayer-safe).
    /// </summary>
    public class PostWaveUpgradeCardUI : MonoBehaviour
    {
        private const string CatalogResourcePath = "UpgradeCardCatalog";
        private const int CardsToShow = 3;
        private const float OpenClickSpamGuardSeconds = 0.35f;

        private static readonly HashSet<PostWaveUpgradeCardUI> OpenInstances = new HashSet<PostWaveUpgradeCardUI>();
        public static bool IsAnyOpen => OpenInstances.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            OpenInstances.Clear();
        }

        private sealed class CardSlotWidgets
        {
            public GameObject Root;
            public Button Button;
            public Image Background;
            public Outline RimOutline;
            public Image TopAccent;
            public Text TitleText;
            public Image IconImage;
            public Text FallbackGlyphText;
            public Text ValueText;
            public Text DescriptionText;
            public Image SelectBar;
            public Text SelectLabel;
            public UpgradeCardData BoundCard;
        }

        private readonly List<UpgradeCardData> _pool = new List<UpgradeCardData>();
        private readonly List<UpgradeCardData> _fallbackInstances = new List<UpgradeCardData>();
        private readonly CardSlotWidgets[] _slots = new CardSlotWidgets[CardsToShow];

        private GameObject _canvasObj;
        private GameObject _overlayRoot;
        private Text _headerText;
        private Text _subHeaderText;
        private Button _confirmButton;
        private Image _confirmBg;
        private Outline _confirmOutline;
        private Text _confirmLabel;
        private Action<UpgradeCardData> _onCardPicked;
        private int _selectedIndex = -1;
        private float _openedAtUnscaledTime;
        private bool _isBuilt;
        private bool _isVisible;

        public bool IsVisible => _isVisible && _overlayRoot != null && _overlayRoot.activeSelf;

        private void Awake()
        {
            EnsureBuilt();
            LoadCardPool();
            Hide();
        }

        private void OnDisable()
        {
            OpenInstances.Remove(this);
        }

        private void OnDestroy()
        {
            OpenInstances.Remove(this);

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null && _slots[i].Button != null)
                {
                    _slots[i].Button.onClick.RemoveAllListeners();
                }
            }

            if (_confirmButton != null)
            {
                _confirmButton.onClick.RemoveAllListeners();
            }

            for (int i = 0; i < _fallbackInstances.Count; i++)
            {
                if (_fallbackInstances[i] != null)
                {
                    Destroy(_fallbackInstances[i]);
                }
            }

            _fallbackInstances.Clear();
        }

        /// <summary>
        /// Draws 3 distinct random upgrade cards from the 4-card pool and opens the selection overlay.
        /// </summary>
        public void ShowRandomCards(int clearedWaveNumber, int totalWaves, Action<UpgradeCardData> onCardPicked)
        {
            EnsureBuilt();
            if (_pool.Count == 0)
            {
                LoadCardPool();
            }

            _onCardPicked = onCardPicked;

            int safeTotal = Mathf.Max(1, totalWaves);
            int safeWave = Mathf.Clamp(clearedWaveNumber, 1, safeTotal);
            if (_headerText != null)
            {
                _headerText.text = $"WAVE {safeWave}/{safeTotal} CLEARED  •  MONSTER BOOST!";
            }

            if (_subHeaderText != null)
            {
                _subHeaderText.text = "PICK YOUR MONSTER FUEL — CLICK A CARD, THEN CONFIRM";
            }

            // Reset selection & add anti-spam guard so a final sword-click cannot pick a card accidentally.
            _selectedIndex = -1;
            _openedAtUnscaledTime = Time.unscaledTime;

            // Fisher-Yates shuffle on a copy so we pick 3 distinct cards every wave.
            List<UpgradeCardData> shuffled = new List<UpgradeCardData>(_pool);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                UpgradeCardData tmp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = tmp;
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                CardSlotWidgets slot = _slots[i];
                if (slot == null || slot.Root == null)
                {
                    continue;
                }

                if (i < shuffled.Count && shuffled[i] != null)
                {
                    BindSlot(slot, shuffled[i]);
                    slot.Root.SetActive(true);
                }
                else
                {
                    slot.BoundCard = null;
                    slot.Root.SetActive(false);
                }
            }

            RefreshSelectionVisuals();
            _overlayRoot.SetActive(true);
            _isVisible = true;
            OpenInstances.Add(this);
        }

        /// <summary>
        /// Closes the upgrade card picker cleanly without firing the pick callback.
        /// </summary>
        public void Hide()
        {
            _onCardPicked = null;
            _selectedIndex = -1;
            _isVisible = false;
            OpenInstances.Remove(this);

            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(false);
            }
        }

        private void HandleCardClicked(int slotIndex)
        {
            if (!_isVisible || slotIndex < 0 || slotIndex >= _slots.Length)
            {
                return;
            }

            // Ignore accidental left-clicks carried over from killing the last enemy.
            if (Time.unscaledTime - _openedAtUnscaledTime < OpenClickSpamGuardSeconds)
            {
                return;
            }

            if (_slots[slotIndex] == null || _slots[slotIndex].BoundCard == null || !_slots[slotIndex].Root.activeSelf)
            {
                return;
            }

            _selectedIndex = slotIndex;
            UiSfxPlayer.Instance?.PlayClick();
            RefreshSelectionVisuals();
        }

        private void HandleConfirmClicked()
        {
            if (!_isVisible || _selectedIndex < 0 || _selectedIndex >= _slots.Length)
            {
                return;
            }

            if (Time.unscaledTime - _openedAtUnscaledTime < OpenClickSpamGuardSeconds)
            {
                return;
            }

            UpgradeCardData picked = _slots[_selectedIndex]?.BoundCard;
            if (picked == null)
            {
                return;
            }

            Action<UpgradeCardData> callback = _onCardPicked;
            UiSfxPlayer.Instance?.PlayClick();
            Hide();
            callback?.Invoke(picked);
        }

        private void RefreshSelectionVisuals()
        {
            bool hasSelection = _selectedIndex >= 0 && _selectedIndex < _slots.Length &&
                                _slots[_selectedIndex] != null && _slots[_selectedIndex].BoundCard != null;

            for (int i = 0; i < _slots.Length; i++)
            {
                CardSlotWidgets slot = _slots[i];
                if (slot == null || slot.Root == null || slot.BoundCard == null)
                {
                    continue;
                }

                bool selected = i == _selectedIndex;
                Color accent = ResolveAccentColor(slot.BoundCard);

                slot.Root.transform.localScale = selected
                    ? new Vector3(1.05f, 1.05f, 1f)
                    : (hasSelection ? new Vector3(0.96f, 0.96f, 1f) : Vector3.one);

                if (slot.Background != null)
                {
                    slot.Background.color = selected
                        ? new Color(0.10f, 0.14f, 0.12f, 0.99f)
                        : (hasSelection ? new Color(0.045f, 0.055f, 0.050f, 0.88f) : new Color(0.06f, 0.08f, 0.072f, 0.97f));
                }

                if (slot.RimOutline != null)
                {
                    slot.RimOutline.effectColor = selected
                        ? new Color(accent.r, accent.g, accent.b, 1f)
                        : new Color(accent.r, accent.g, accent.b, hasSelection ? 0.35f : 0.78f);
                    slot.RimOutline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(2f, -2f);
                }

                if (slot.IconImage != null)
                {
                    slot.IconImage.color = selected || !hasSelection
                        ? Color.white
                        : new Color(0.70f, 0.74f, 0.72f, 0.85f);
                }

                if (slot.SelectBar != null)
                {
                    slot.SelectBar.color = selected
                        ? accent
                        : new Color(accent.r, accent.g, accent.b, hasSelection ? 0.12f : 0.22f);
                }

                if (slot.SelectLabel != null)
                {
                    slot.SelectLabel.text = selected ? "SELECTED" : "SELECT";
                    slot.SelectLabel.color = selected
                        ? new Color(0.03f, 0.04f, 0.035f, 1f)
                        : accent;
                }
            }

            if (_confirmButton != null)
            {
                _confirmButton.interactable = hasSelection;
            }

            if (_confirmBg != null)
            {
                _confirmBg.color = hasSelection
                    ? new Color(0.267f, 1f, 0.102f, 0.96f)
                    : new Color(0.14f, 0.16f, 0.15f, 0.85f);
            }

            if (_confirmOutline != null)
            {
                _confirmOutline.effectColor = hasSelection
                    ? new Color(0.85f, 1f, 0.75f, 0.95f)
                    : new Color(0.32f, 0.36f, 0.34f, 0.6f);
            }

            if (_confirmLabel != null)
            {
                if (hasSelection)
                {
                    string pickedTitle = _slots[_selectedIndex].BoundCard.cardTitle;
                    _confirmLabel.text = $"CONFIRM: {pickedTitle.ToUpperInvariant()}";
                    _confirmLabel.color = new Color(0.03f, 0.05f, 0.03f, 1f);
                }
                else
                {
                    _confirmLabel.text = "PICK A MONSTER BOOST";
                    _confirmLabel.color = new Color(0.62f, 0.67f, 0.64f, 1f);
                }
            }
        }

        private void BindSlot(CardSlotWidgets slot, UpgradeCardData card)
        {
            slot.BoundCard = card;
            Color accent = ResolveAccentColor(card);

            if (slot.RimOutline != null)
            {
                slot.RimOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.90f);
            }

            if (slot.TopAccent != null)
            {
                slot.TopAccent.color = accent;
            }

            if (slot.TitleText != null)
            {
                slot.TitleText.text = string.IsNullOrWhiteSpace(card.cardTitle)
                    ? card.statType.ToString().ToUpperInvariant()
                    : card.cardTitle.ToUpperInvariant();
                slot.TitleText.color = new Color(0.96f, 0.98f, 0.97f, 1f);
            }

            Sprite icon = card.cardIcon != null ? card.cardIcon : card.canIcon;
            if (slot.IconImage != null)
            {
                if (icon != null)
                {
                    slot.IconImage.sprite = icon;
                    slot.IconImage.color = Color.white;
                    slot.IconImage.enabled = true;
                    if (slot.FallbackGlyphText != null) slot.FallbackGlyphText.enabled = false;
                }
                else
                {
                    slot.IconImage.sprite = null;
                    slot.IconImage.enabled = false;
                    if (slot.FallbackGlyphText != null)
                    {
                        slot.FallbackGlyphText.enabled = true;
                        slot.FallbackGlyphText.color = accent;
                        slot.FallbackGlyphText.text = ResolveFallbackLabel(card.statType);
                    }
                }
            }

            if (slot.ValueText != null)
            {
                slot.ValueText.text = FormatValueBadge(card);
                slot.ValueText.color = accent;
            }

            if (slot.DescriptionText != null)
            {
                slot.DescriptionText.text = FormatEffectDescription(card);
            }

            if (slot.SelectBar != null)
            {
                slot.SelectBar.color = new Color(accent.r, accent.g, accent.b, 0.22f);
            }

            if (slot.SelectLabel != null)
            {
                slot.SelectLabel.color = accent;
                slot.SelectLabel.text = "SELECT";
            }
        }

        private void LoadCardPool()
        {
            _pool.Clear();

            UpgradeCardCatalog catalog = Resources.Load<UpgradeCardCatalog>(CatalogResourcePath);
            if (catalog != null && catalog.cards != null)
            {
                for (int i = 0; i < catalog.cards.Length; i++)
                {
                    UpgradeCardData c = catalog.cards[i];
                    if (c != null && !c.isReservedPlaceholder && c.statType != UpgradeStatType.SpecialAbility)
                    {
                        _pool.Add(c);
                    }
                }
            }

            if (_pool.Count < CardsToShow)
            {
                _pool.Clear();
                _pool.Add(CreateFallbackCard("Monster Health", "+25 Monster Health", "Unleash Monster Health! +25 Max HP & instant +25 heal.", UpgradeStatType.MaxHealth, 25f, MonsterCanColor.Red, new Color(0.902f, 0.1333f, 0.2196f, 1f)));
                _pool.Add(CreateFallbackCard("Monster Attack", "+5 Monster Power", "Fuel your blade! +5 raw Monster damage every swing.", UpgradeStatType.AttackDamage, 5f, MonsterCanColor.Gold, new Color(1f, 0.7216f, 0f, 1f)));
                _pool.Add(CreateFallbackCard("Monster Attack Speed", "+0.30 / sec Rush", "Pure Monster Energy! +0.30 faster swings per second.", UpgradeStatType.AttackSpeed, 0.3f, MonsterCanColor.Blue, new Color(0f, 0.7059f, 1f, 1f)));
                _pool.Add(CreateFallbackCard("Monster Movement", "+1.0 m/s Surge", "Overcharged speed! +1.0 m/s Monster rush across the arena.", UpgradeStatType.MoveSpeed, 1f, MonsterCanColor.Silver, new Color(0.8627f, 0.8902f, 0.9255f, 1f)));
            }
        }

        private UpgradeCardData CreateFallbackCard(
            string title,
            string valueText,
            string description,
            UpgradeStatType statType,
            float amount,
            MonsterCanColor canColor,
            Color tint)
        {
            UpgradeCardData card = ScriptableObject.CreateInstance<UpgradeCardData>();
            card.cardTitle = title;
            card.valueDisplayText = valueText;
            card.description = description;
            card.statType = statType;
            card.upgradeAmount = amount;
            card.canColor = canColor;
            card.canColorTint = tint;
            _fallbackInstances.Add(card);
            return card;
        }

        private void EnsureBuilt()
        {
            if (_isBuilt)
            {
                return;
            }

            _isBuilt = true;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _canvasObj = new GameObject("PostWaveUpgradeCard_Canvas");
            _canvasObj.transform.SetParent(transform, false);
            Canvas canvas = _canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 46;

            CanvasScaler scaler = _canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _canvasObj.AddComponent<GraphicRaycaster>();

            _overlayRoot = new GameObject("UpgradeCardOverlay");
            _overlayRoot.transform.SetParent(_canvasObj.transform, false);
            RectTransform overlayRt = _overlayRoot.AddComponent<RectTransform>();
            StretchFull(overlayRt);

            Image backdrop = _overlayRoot.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.03f, 0.025f, 0.84f);
            backdrop.raycastTarget = true;

            _headerText = CreateText(_overlayRoot.transform, "HeaderText", font, 40, new Vector2(0f, 345f), new Vector2(1000f, 56f),
                new Color(0.267f, 1f, 0.102f, 1f), FontStyle.Bold);
            _headerText.text = "WAVE CLEARED";

            _subHeaderText = CreateText(_overlayRoot.transform, "SubHeaderText", font, 22, new Vector2(0f, 296f), new Vector2(900f, 36f),
                new Color(0.84f, 0.90f, 0.86f, 1f), FontStyle.Bold);
            _subHeaderText.text = "CHOOSE 1 OF 3 RANDOM UPGRADES";

            // Row of 3 centered cards: 360px wide, 490px tall, 40px gap (total width = 1160px).
            // Cards span Y [-245..+245] around Y=+12 -> [-233..+257], leaving clean room for Confirm button below!
            const float cardW = 360f;
            const float cardH = 490f;
            const float gap = 40f;
            float startX = -(cardW + gap);

            for (int i = 0; i < CardsToShow; i++)
            {
                float x = startX + i * (cardW + gap);
                _slots[i] = BuildCardSlot(_overlayRoot.transform, font, i, new Vector2(x, 12f), new Vector2(cardW, cardH));
            }

            // Bottom CONFIRM button (disabled until a card is clicked & highlighted).
            BuildConfirmButton(_overlayRoot.transform, font, new Vector2(0f, -310f), new Vector2(390f, 62f));
        }

        private void BuildConfirmButton(Transform parent, Font font, Vector2 anchoredPos, Vector2 size)
        {
            GameObject confirmGo = new GameObject("ConfirmUpgradeButton");
            confirmGo.transform.SetParent(parent, false);
            RectTransform rt = confirmGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            _confirmBg = confirmGo.AddComponent<Image>();
            _confirmBg.color = new Color(0.14f, 0.16f, 0.15f, 0.85f);

            _confirmOutline = confirmGo.AddComponent<Outline>();
            _confirmOutline.effectColor = new Color(0.32f, 0.36f, 0.34f, 0.6f);
            _confirmOutline.effectDistance = new Vector2(2f, -2f);

            _confirmButton = confirmGo.AddComponent<Button>();
            _confirmButton.targetGraphic = _confirmBg;
            ColorBlock colors = _confirmButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.75f);
            colors.fadeDuration = 0.08f;
            _confirmButton.colors = colors;
            _confirmButton.interactable = false;
            _confirmButton.onClick.AddListener(HandleConfirmClicked);

            _confirmLabel = CreateText(confirmGo.transform, "ConfirmLabel", font, 22, Vector2.zero, new Vector2(size.x - 24f, size.y - 10f),
                new Color(0.62f, 0.67f, 0.64f, 1f), FontStyle.Bold);
            _confirmLabel.text = "SELECT A CARD FIRST";
            _confirmLabel.resizeTextForBestFit = true;
            _confirmLabel.resizeTextMinSize = 14;
            _confirmLabel.resizeTextMaxSize = 22;
        }

        private CardSlotWidgets BuildCardSlot(Transform parent, Font font, int index, Vector2 anchoredPos, Vector2 size)
        {
            CardSlotWidgets slot = new CardSlotWidgets();

            GameObject cardGo = new GameObject($"UpgradeCard_{index + 1}");
            cardGo.transform.SetParent(parent, false);
            RectTransform rt = cardGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = cardGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.072f, 0.97f);

            Outline rim = cardGo.AddComponent<Outline>();
            rim.effectColor = new Color(0.267f, 1f, 0.102f, 0.85f);
            rim.effectDistance = new Vector2(2.5f, -2.5f);

            Button btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            int capturedIndex = index;
            btn.onClick.AddListener(() => HandleCardClicked(capturedIndex));

            // Top color accent strip
            GameObject accentGo = new GameObject("TopAccent");
            accentGo.transform.SetParent(cardGo.transform, false);
            RectTransform accentRt = accentGo.AddComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 1f);
            accentRt.anchorMax = new Vector2(1f, 1f);
            accentRt.pivot = new Vector2(0.5f, 1f);
            accentRt.anchoredPosition = Vector2.zero;
            accentRt.sizeDelta = new Vector2(0f, 8f);
            Image accentImg = accentGo.AddComponent<Image>();
            accentImg.color = Color.white;
            accentImg.raycastTarget = false;

            // Card Title
            Text title = CreateText(cardGo.transform, "Title", font, 26, new Vector2(0f, 198f), new Vector2(320f, 42f), Color.white, FontStyle.Bold);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 26;

            // Centered Ability Image Frame + Sprite (preserveAspect keeps proportions exact!)
            GameObject iconFrameGo = new GameObject("IconFrame");
            iconFrameGo.transform.SetParent(cardGo.transform, false);
            RectTransform frameRt = iconFrameGo.AddComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0.5f);
            frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.anchoredPosition = new Vector2(0f, 36f);
            frameRt.sizeDelta = new Vector2(268f, 268f);
            Image frameBg = iconFrameGo.AddComponent<Image>();
            frameBg.color = new Color(0.03f, 0.04f, 0.036f, 0.72f);
            frameBg.raycastTarget = false;

            GameObject iconGo = new GameObject("AbilityImage");
            iconGo.transform.SetParent(iconFrameGo.transform, false);
            RectTransform iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(8f, 8f);
            iconRt.offsetMax = new Vector2(-8f, -8f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            Text fallbackGlyph = CreateText(iconFrameGo.transform, "FallbackGlyph", font, 44, Vector2.zero, new Vector2(220f, 120f), Color.white, FontStyle.Bold);
            fallbackGlyph.enabled = false;

            // Bold value directly below the image
            Text valueText = CreateText(cardGo.transform, "ValueBadge", font, 28, new Vector2(0f, -124f), new Vector2(320f, 40f), Color.white, FontStyle.Bold);
            valueText.resizeTextForBestFit = true;
            valueText.resizeTextMinSize = 18;
            valueText.resizeTextMaxSize = 28;

            // Concise effect description below value
            Text descText = CreateText(cardGo.transform, "Description", font, 17, new Vector2(0f, -172f), new Vector2(316f, 56f), new Color(0.86f, 0.90f, 0.88f, 1f), FontStyle.Normal);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Overflow;
            descText.resizeTextForBestFit = true;
            descText.resizeTextMinSize = 13;
            descText.resizeTextMaxSize = 17;

            // Bottom SELECT pill
            GameObject selGo = new GameObject("SelectBar");
            selGo.transform.SetParent(cardGo.transform, false);
            RectTransform selRt = selGo.AddComponent<RectTransform>();
            selRt.anchorMin = new Vector2(0.5f, 0f);
            selRt.anchorMax = new Vector2(0.5f, 0f);
            selRt.pivot = new Vector2(0.5f, 0f);
            selRt.anchoredPosition = new Vector2(0f, 18f);
            selRt.sizeDelta = new Vector2(240f, 40f);
            Image selBg = selGo.AddComponent<Image>();
            selBg.raycastTarget = false;

            Text selLabel = CreateText(selGo.transform, "SelectLabel", font, 18, Vector2.zero, new Vector2(220f, 36f), Color.white, FontStyle.Bold);

            slot.Root = cardGo;
            slot.Button = btn;
            slot.Background = bg;
            slot.RimOutline = rim;
            slot.TopAccent = accentImg;
            slot.TitleText = title;
            slot.IconImage = iconImg;
            slot.FallbackGlyphText = fallbackGlyph;
            slot.ValueText = valueText;
            slot.DescriptionText = descText;
            slot.SelectBar = selBg;
            slot.SelectLabel = selLabel;
            return slot;
        }

        private static Text CreateText(Transform parent, string name, Font font, int fontSize, Vector2 anchoredPos, Vector2 size, Color color, FontStyle style)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Color ResolveAccentColor(UpgradeCardData card)
        {
            if (card.canColorTint.a > 0.1f && card.canColorTint != Color.white)
            {
                return card.canColorTint;
            }

            switch (card.statType)
            {
                case UpgradeStatType.MaxHealth: return new Color(0.902f, 0.1333f, 0.2196f, 1f);
                case UpgradeStatType.AttackDamage: return new Color(1f, 0.7216f, 0f, 1f);
                case UpgradeStatType.AttackSpeed: return new Color(0f, 0.7059f, 1f, 1f);
                default: return new Color(0.8627f, 0.8902f, 0.9255f, 1f);
            }
        }

        private static string FormatValueBadge(UpgradeCardData card)
        {
            if (!string.IsNullOrWhiteSpace(card.valueDisplayText))
            {
                return card.valueDisplayText.ToUpperInvariant();
            }

            switch (card.statType)
            {
                case UpgradeStatType.MaxHealth: return $"+{Mathf.RoundToInt(card.upgradeAmount)} MONSTER HEALTH";
                case UpgradeStatType.AttackDamage: return $"+{Mathf.RoundToInt(card.upgradeAmount)} MONSTER POWER";
                case UpgradeStatType.AttackSpeed: return $"+{card.upgradeAmount:0.00} / SEC RUSH";
                case UpgradeStatType.MoveSpeed: return $"+{card.upgradeAmount:0.0} m/s SURGE";
                default: return $"+{card.upgradeAmount:0.#}";
            }
        }

        private static string FormatEffectDescription(UpgradeCardData card)
        {
            if (!string.IsNullOrWhiteSpace(card.description))
            {
                return card.description;
            }

            switch (card.statType)
            {
                case UpgradeStatType.MaxHealth: return $"Unleash Monster Health! +{Mathf.RoundToInt(card.upgradeAmount)} Max HP & instant +{Mathf.RoundToInt(card.upgradeAmount)} heal.";
                case UpgradeStatType.AttackDamage: return $"Fuel your blade! +{Mathf.RoundToInt(card.upgradeAmount)} raw Monster damage every swing.";
                case UpgradeStatType.AttackSpeed: return $"Pure Monster Energy! +{card.upgradeAmount:0.00} faster swings per second.";
                case UpgradeStatType.MoveSpeed: return $"Overcharged speed! +{card.upgradeAmount:0.0} m/s Monster rush across the arena.";
                default: return "Improves your knight's combat stats.";
            }
        }

        private static string ResolveFallbackLabel(UpgradeStatType statType)
        {
            switch (statType)
            {
                case UpgradeStatType.MaxHealth: return "+HP";
                case UpgradeStatType.AttackDamage: return "+DMG";
                case UpgradeStatType.AttackSpeed: return "+AS";
                default: return "+SPD";
            }
        }
    }
}
