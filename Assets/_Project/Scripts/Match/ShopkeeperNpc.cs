using System;
using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Network;
using MonsterKnight.Player;
using MonsterKnight.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Drop onto ANY NPC / Merchant GameObject in the Pre-Duel Safe Hub (or any scene).
    /// - Smoothly rotates (Y-axis only) to face the nearest player.
    /// - Press E within interactRange to open a clean dark-neon vertical LIST of all
    ///   3 Sword Skills (1/2/3) and 6 Sword Enchants with price, full effect description,
    ///   cooldown readout, and live BUY / OWNED / EQUIPPED status!
    /// </summary>
    public class ShopkeeperNpc : MonoBehaviour
    {
        [Serializable]
        private struct ShopEntry
        {
            public string title;
            public string keyTag;
            public string description;
            public int cost;
            public Color accentColor;
            public Sprite icon;
            public SwordSkillId skillId;
            public SwordEnchantType enchantType;
            public bool isSkill;
        }

        private struct EntryRowUI
        {
            public ShopEntry data;
            public Button buyButton;
            public Text buttonText;
            public Image buttonBg;
        }

        [Header("NPC Behavior")]
        [SerializeField] private string npcDisplayName = "MONSTER MERCHANT";
        [SerializeField] private float interactRange = 4.5f;
        [SerializeField] private bool facePlayer = true;
        [SerializeField] private float turnSpeed = 6f;

        [Header("Skill Prices (Classic Green Cans)")]
        [SerializeField] private int thrustCost = 10;
        [SerializeField] private int spinCost = 12;
        [SerializeField] private int leapCost = 12;

        [Header("Sword Enchant Prices (Classic Green Cans)")]
        [SerializeField] private int fireCost = 10;
        [SerializeField] private int slowCost = 8;
        [SerializeField] private int lightningCost = 14;
        [SerializeField] private int lifestealCost = 10;
        [SerializeField] private int bleedCost = 10;
        [SerializeField] private int guardBreakerCost = 12;

        [Header("Monster Can Icons (6 Enchants)")]
        [SerializeField] private Sprite fireCanIcon;
        [SerializeField] private Sprite slowCanIcon;
        [SerializeField] private Sprite lightningCanIcon;
        [SerializeField] private Sprite lifestealCanIcon;
        [SerializeField] private Sprite bleedCanIcon;
        [SerializeField] private Sprite guardBreakerCanIcon;

        [Header("Optional References (Auto-resolved)")]
        [SerializeField] private PlayerSwordSkills localSkills;
        [SerializeField] private SwordEnchantSystem localEnchants;
        [SerializeField] private CurrencyWallet localWallet;
        [SerializeField] private CursorController localCursor;
        [SerializeField] private NetworkMatchManager matchManager;

        private readonly List<EntryRowUI> _rows = new List<EntryRowUI>();
        private GameObject _panel;
        private GameObject _hintRoot;
        private Text _hintText;
        private Text _balanceText;
        private bool _isOpen;
        private bool _inRange;
        private MatchPhase _lastObservedPhase = MatchPhase.Lobby;
        private bool _hasObservedPhase;

        private static readonly HashSet<ShopkeeperNpc> OpenShops = new HashSet<ShopkeeperNpc>();
        private static int _lastClosedFrame = -1;
        public static bool IsAnyOpen => OpenShops.Count > 0;
        public static bool WasClosedThisFrame => _lastClosedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticOpenState()
        {
            OpenShops.Clear();
            _lastClosedFrame = -1;
        }

        public bool IsOpen => _isOpen;

        private void Start()
        {
            BuildMerchantListUi();
            _panel.SetActive(false);
            BindMatchManager(FindFirstObjectByType<NetworkMatchManager>());
        }

        private void OnDisable()
        {
            ForceCloseWithoutRelocking();
            if (_hintRoot != null)
            {
                _hintRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            OpenShops.Remove(this);
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
            }
        }

        private void Update()
        {
            if (localSkills == null)
            {
                TryBindLocalPlayer();
            }

            if (localSkills == null)
            {
                if (_hintRoot != null && _hintRoot.activeSelf)
                {
                    _hintRoot.SetActive(false);
                }
                return;
            }

            if (matchManager == null && NetworkMatchManager.Instance != null)
            {
                BindMatchManager(NetworkMatchManager.Instance);
            }

            Vector3 toPlayer = localSkills.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (facePlayer && toPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
            }

            _inRange = dist <= interactRange;
            if (_hintRoot != null)
            {
                bool showHint = _inRange && !_isOpen && (localCursor == null || localCursor.IsGameplayInputActive);
                if (showHint)
                {
                    _hintText.text = $"[E] / CLICK  {npcDisplayName}";
                }
                _hintRoot.SetActive(showHint);
            }

            if (_isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseShop();
                return;
            }

            if (_inRange && !_isOpen && (localCursor == null || localCursor.IsGameplayInputActive) && TryCheckClickOnMerchant())
            {
                OpenShop();
            }
            else if (_inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (_isOpen) CloseShop();
                else if (localCursor == null || localCursor.IsGameplayInputActive) OpenShop();
            }
            else if (_isOpen && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                CloseShop();
            }

            if (_isOpen)
            {
                RefreshListState();
            }
        }

        private bool TryCheckClickOnMerchant()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return false;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return false;
            }

            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactRange + 2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform) || transform.IsChildOf(hit.transform))
                {
                    return true;
                }
            }

            // Fallback: generous forward angle check when NPC has no collider!
            Vector3 toNpc = (transform.position + Vector3.up * 1.0f) - cam.transform.position;
            return toNpc.magnitude <= interactRange + 0.5f && Vector3.Angle(cam.transform.forward, toNpc) <= 28f;
        }

        public void OpenShop()
        {
            TryBindLocalPlayer();
            _isOpen = true;
            OpenShops.Add(this);
            if (_panel != null) _panel.SetActive(true);
            if (_hintRoot != null) _hintRoot.SetActive(false);
            if (localCursor != null)
            {
                localCursor.SetGameplayInputActive(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            UiSfxPlayer.Instance?.PlayClick();
            RefreshListState();
        }

        public void CloseShop()
        {
            if (!_isOpen) return;
            _isOpen = false;
            _lastClosedFrame = Time.frameCount;
            OpenShops.Remove(this);
            if (_panel != null) _panel.SetActive(false);
            if (localCursor != null)
            {
                localCursor.SetGameplayInputActive(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            UiSfxPlayer.Instance?.PlayClick();
        }

        public void ForceCloseWithoutRelocking()
        {
            _isOpen = false;
            OpenShops.Remove(this);
            if (_panel != null) _panel.SetActive(false);
            if (_hintRoot != null) _hintRoot.SetActive(false);
        }

        private void HandleBuyClicked(ShopEntry entry)
        {
            if (localWallet == null)
            {
                TryBindLocalPlayer();
            }

            if (entry.isSkill)
            {
                if (localSkills == null || localSkills.EquippedSkill == entry.skillId) return;
                if (localWallet != null && !localWallet.TrySpend(entry.cost))
                {
                    UiSfxPlayer.Instance?.PlayErrorBuzz();
                    return;
                }
                localSkills.UnlockSkill(entry.skillId);
                UiSfxPlayer.Instance?.PlayShopBuy();
            }
            else
            {
                if (localEnchants == null || !localEnchants.CanAddEnchant(entry.enchantType)) return;
                if (localWallet != null && !localWallet.TrySpend(entry.cost))
                {
                    UiSfxPlayer.Instance?.PlayErrorBuzz();
                    return;
                }
                localEnchants.TryAddEnchant(entry.enchantType);
                UiSfxPlayer.Instance?.PlayShopBuy();
            }

            RefreshListState();
        }

        private void MarkReadyForDuel()
        {
            UiSfxPlayer.Instance?.PlayCardPick();
            CloseShop();
            if (localSkills != null && localSkills.TryGetComponent(out PlayerMatchProgress progress))
            {
                progress.SetReadyForPvP(true);
            }
            if (matchManager != null)
            {
                matchManager.NotifyReadyStateChanged();
            }
        }

        private void RefreshListState()
        {
            int cans = localWallet != null ? localWallet.ClassicCans : 0;
            int enchantCount = localEnchants != null ? localEnchants.EquippedCount : 0;
            bool enchantsFull = enchantCount >= SwordEnchantSystem.MaxActiveEnchants;

            if (_balanceText != null)
            {
                _balanceText.text = $"MONSTER BLOOD: {cans}  •  ENCH: {enchantCount}/3";
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                EntryRowUI row = _rows[i];
                bool owned = row.data.isSkill
                    ? (localSkills != null && localSkills.EquippedSkill == row.data.skillId)
                    : (localEnchants != null && localEnchants.HasEnchant(row.data.enchantType));

                bool hasOtherSkill = row.data.isSkill && localSkills != null && localSkills.EquippedSkill != SwordSkillId.None && !owned;
                bool canAfford = cans >= row.data.cost || localWallet == null;

                if (owned)
                {
                    row.buttonText.text = "EQUIPPED";
                    row.buttonBg.color = new Color(0.16f, 0.36f, 0.16f, 1f);
                    row.buyButton.interactable = false;
                }
                else if (!row.data.isSkill && enchantsFull)
                {
                    row.buttonText.text = "MAX 3/3";
                    row.buttonBg.color = new Color(0.22f, 0.22f, 0.24f, 1f);
                    row.buyButton.interactable = false;
                }
                else if (canAfford)
                {
                    row.buttonText.text = hasOtherSkill ? $"SWAP ({row.data.cost})" : $"BUY ({row.data.cost})";
                    row.buttonBg.color = new Color(0.14f, 0.56f, 0.08f, 1f);
                    row.buyButton.interactable = true;
                }
                else
                {
                    row.buttonText.text = $"NEED {row.data.cost}";
                    row.buttonBg.color = new Color(0.24f, 0.16f, 0.16f, 1f);
                    row.buyButton.interactable = false;
                }
            }
        }

        private List<ShopEntry> GetCatalog()
        {
            EnsureEditorCanIconsLoaded();

            return new List<ShopEntry>
            {
                new ShopEntry { isSkill = true, skillId = SwordSkillId.DashThrust, keyTag = "[KEY 1]", title = "Dash Thrust", description = "Dash forward with sword straight ahead. 26 DMG (1.45x) • CD 5s", cost = thrustCost, accentColor = new Color(0.267f, 1f, 0.102f, 1f) },
                new ShopEntry { isSkill = true, skillId = SwordSkillId.WhirlwindSpin, keyTag = "[KEY 1]", title = "Whirlwind Spin", description = "Raise arms overhead, then spin 360° for 2.6s. 8 DMG/tick AoE • CD 11s", cost = spinCost, accentColor = new Color(0.267f, 1f, 0.102f, 1f) },
                new ShopEntry { isSkill = true, skillId = SwordSkillId.LeapSlam, keyTag = "[KEY 1]", title = "Leap Slam", description = "Jump forward and slam down in AoE (3.2m) + knockback. 40 DMG • CD 9s", cost = leapCost, accentColor = new Color(1f, 0.722f, 0f, 1f) },

                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Fire, keyTag = "ON-HIT", title = "Ultra Gold (Burn)", description = "Ignites target: 2 DMG every 0.5s for 2s (8 DMG total) • CD 6s", cost = fireCost, accentColor = new Color(1f, 0.7216f, 0f, 1f), icon = fireCanIcon },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Slow, keyTag = "ON-HIT", title = "Ultra White (Slow)", description = "Slows walk speed by -35% for 1.0s (Dash still allowed!) • CD 5s", cost = slowCost, accentColor = new Color(0.8627f, 0.8902f, 0.9255f, 1f), icon = slowCanIcon },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Lightning, keyTag = "ON-HIT", title = "Ultra Blue (Lightning)", description = "Marks target: strikes after 2.0s delay for 20 DMG (blockable) • CD 10s", cost = lightningCost, accentColor = new Color(0f, 0.7059f, 1f, 1f), icon = lightningCanIcon },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Lifesteal, keyTag = "ON-HIT", title = "Original Green (Lifesteal)", description = "Heals 20% of unblocked damage dealt (capped at Max HP) • CD 4s", cost = lifestealCost, accentColor = new Color(0.2667f, 1f, 0.1020f, 1f), icon = lifestealCanIcon },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Bleed, keyTag = "ON-HIT", title = "Ultra Red (Bleed)", description = "Deep wound: 3 DMG every 1.0s for 3s (9 DMG total) • CD 7s", cost = bleedCost, accentColor = new Color(0.9020f, 0.1333f, 0.2196f, 1f), icon = bleedCanIcon },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.GuardBreaker, keyTag = "ON-HIT", title = "Ultra Violet (Guard Breaker)", description = "Cuts enemy Block mitigation (-75% -> -45%). Ignored by Parry • CD 8s", cost = guardBreakerCost, accentColor = new Color(0.6157f, 0.3059f, 0.8667f, 1f), icon = guardBreakerCanIcon }
            };
        }

        private void EnsureEditorCanIconsLoaded()
        {
#if UNITY_EDITOR
            if (fireCanIcon == null) fireCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/attack power/spr_card_attack_power.png");
            if (slowCanIcon == null) slowCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/movement speed/spr_card_move_speed.png");
            if (lightningCanIcon == null) lightningCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/attack speed/spr_card_attack_speed.png");
            if (lifestealCanIcon == null) lifestealCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/classic currency/spr_can_classic.png");
            if (bleedCanIcon == null) bleedCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/max health/spr_card_max_health.png");
            if (guardBreakerCanIcon == null) guardBreakerCanIcon = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/media/pics/cards/special ability/spr_card_special.png");
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            EnsureEditorCanIconsLoaded();
        }
#endif

        private void BuildMerchantListUi()
        {
            GameObject canvasGo = new GameObject("ShopkeeperNpc_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            canvasGo.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color neon = new Color(0.267f, 1f, 0.102f, 1f);

            // Proximity prompt pill
            _hintRoot = new GameObject("InteractHint");
            _hintRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform hrt = _hintRoot.AddComponent<RectTransform>();
            hrt.anchoredPosition = new Vector2(0f, -165f);
            hrt.sizeDelta = new Vector2(520f, 52f);
            Image hintBg = _hintRoot.AddComponent<Image>();
            hintBg.color = new Color(0.045f, 0.055f, 0.050f, 0.88f);
            Outline hintOutline = _hintRoot.AddComponent<Outline>();
            hintOutline.effectColor = new Color(neon.r, neon.g, neon.b, 0.85f);
            hintOutline.effectDistance = new Vector2(1.5f, -1.5f);
            _hintText = MakeText(_hintRoot.transform, $"[E] / CLICK  {npcDisplayName}", 22, Vector2.zero, new Vector2(500f, 44f), neon, font, TextAnchor.MiddleCenter);
            _hintRoot.SetActive(false);

            // Dim fullscreen backdrop
            _panel = new GameObject("MerchantOverlay");
            _panel.transform.SetParent(canvasGo.transform, false);
            RectTransform overlayRt = _panel.AddComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image overlayImg = _panel.AddComponent<Image>();
            overlayImg.color = new Color(0.01f, 0.015f, 0.012f, 0.72f);

            // Spacious Esports Merchant Card (1160 x 850)
            GameObject card = new GameObject("MerchantListCard");
            card.transform.SetParent(_panel.transform, false);
            RectTransform prt = card.AddComponent<RectTransform>();
            prt.sizeDelta = new Vector2(1160f, 850f);
            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.045f, 0.058f, 0.050f, 0.98f);
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(neon.r, neon.g, neon.b, 0.92f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);

            // Top neon header bar
            GameObject topBar = new GameObject("TopAccentBar");
            topBar.transform.SetParent(card.transform, false);
            RectTransform tbRt = topBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.sizeDelta = new Vector2(0f, 7f);
            topBar.AddComponent<Image>().color = neon;

            MakeText(card.transform, npcDisplayName, 36, new Vector2(-235f, 376f), new Vector2(620f, 46f), neon, font, TextAnchor.MiddleLeft);
            MakeText(card.transform, "BUY ACTIVE SKILLS & SWORD ENCHANTS WITH MONSTER BLOOD", 14, new Vector2(-235f, 342f), new Vector2(620f, 22f), new Color(0.72f, 0.78f, 0.75f, 1f), font, TextAnchor.MiddleLeft);

            // Glowing balance pill on top right
            GameObject pill = new GameObject("BalancePill");
            pill.transform.SetParent(card.transform, false);
            RectTransform pillRt = pill.AddComponent<RectTransform>();
            pillRt.anchoredPosition = new Vector2(325f, 362f);
            pillRt.sizeDelta = new Vector2(420f, 52f);
            pill.AddComponent<Image>().color = new Color(0.09f, 0.14f, 0.10f, 1f);
            Outline pillOutline = pill.AddComponent<Outline>();
            pillOutline.effectColor = neon;
            pillOutline.effectDistance = new Vector2(1.5f, -1.5f);
            _balanceText = MakeText(pill.transform, "MONSTER BLOOD: 0  •  ENCH: 0/3", 20, Vector2.zero, new Vector2(396f, 46f), Color.white, font, TextAnchor.MiddleCenter);
            _balanceText.resizeTextForBestFit = true;
            _balanceText.resizeTextMinSize = 13;
            _balanceText.resizeTextMaxSize = 20;

            // Vertical list container with clean section dividers
            GameObject listRoot = new GameObject("ItemsList");
            listRoot.transform.SetParent(card.transform, false);
            RectTransform lrt = listRoot.AddComponent<RectTransform>();
            lrt.anchoredPosition = new Vector2(0f, -12f);
            lrt.sizeDelta = new Vector2(1080f, 650f);
            VerticalLayoutGroup vlg = listRoot.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 7f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _rows.Clear();
            List<ShopEntry> catalog = GetCatalog();
            bool addedSkillsHeader = false;
            bool addedEnchantsHeader = false;

            for (int i = 0; i < catalog.Count; i++)
            {
                ShopEntry entry = catalog[i];

                if (entry.isSkill && !addedSkillsHeader)
                {
                    addedSkillsHeader = true;
                    AddSectionHeader(listRoot.transform, "ACTIVE SWORD SKILL  •  MAX 1 (PRESS KEY [1])", new Color(1f, 0.84f, 0.30f, 1f), font);
                }
                else if (!entry.isSkill && !addedEnchantsHeader)
                {
                    addedEnchantsHeader = true;
                    AddSectionHeader(listRoot.transform, "SWORD ENCHANTS  •  ON-HIT (MAX 3 ACTIVE)", new Color(0.70f, 0.44f, 1f, 1f), font);
                }

                GameObject rowGo = new GameObject($"Row_{entry.title}");
                rowGo.transform.SetParent(listRoot.transform, false);
                RectTransform rrt = rowGo.AddComponent<RectTransform>();
                rrt.sizeDelta = new Vector2(1080f, 58f);
                Image rowBg = rowGo.AddComponent<Image>();
                rowBg.color = new Color(0.082f, 0.104f, 0.094f, 0.96f);
                Outline rowOutline = rowGo.AddComponent<Outline>();
                rowOutline.effectColor = new Color(entry.accentColor.r, entry.accentColor.g, entry.accentColor.b, 0.25f);
                rowOutline.effectDistance = new Vector2(1f, -1f);

                // Thick colored left accent stripe
                GameObject stripe = new GameObject("Accent");
                stripe.transform.SetParent(rowGo.transform, false);
                RectTransform srt = stripe.AddComponent<RectTransform>();
                srt.anchorMin = new Vector2(0f, 0f);
                srt.anchorMax = new Vector2(0f, 1f);
                srt.pivot = new Vector2(0f, 0.5f);
                srt.sizeDelta = new Vector2(10f, 0f);
                stripe.AddComponent<Image>().color = entry.accentColor;

                bool hasIcon = entry.icon != null;
                if (hasIcon)
                {
                    GameObject iconGo = new GameObject("CanIcon");
                    iconGo.transform.SetParent(rowGo.transform, false);
                    RectTransform irt = iconGo.AddComponent<RectTransform>();
                    irt.anchoredPosition = new Vector2(-494f, 0f);
                    irt.sizeDelta = new Vector2(44f, 48f);
                    Image iconImg = iconGo.AddComponent<Image>();
                    iconImg.sprite = entry.icon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                Vector2 titlePos = hasIcon ? new Vector2(-85f, 12f) : new Vector2(-130f, 12f);
                Vector2 titleSize = hasIcon ? new Vector2(750f, 26f) : new Vector2(760f, 26f);
                Vector2 descPos = hasIcon ? new Vector2(-80f, -13f) : new Vector2(-115f, -13f);
                Vector2 descSize = hasIcon ? new Vector2(760f, 24f) : new Vector2(790f, 24f);

                MakeText(rowGo.transform, $"{entry.keyTag}   {entry.title}", 19, titlePos, titleSize, entry.accentColor, font, TextAnchor.MiddleLeft);
                MakeText(rowGo.transform, entry.description, 15, descPos, descSize, new Color(0.90f, 0.93f, 0.92f, 1f), font, TextAnchor.MiddleLeft);

                // Wide crisp Buy Button
                GameObject btnGo = new GameObject("BuyBtn");
                btnGo.transform.SetParent(rowGo.transform, false);
                RectTransform brt = btnGo.AddComponent<RectTransform>();
                brt.anchoredPosition = new Vector2(420f, 0f);
                brt.sizeDelta = new Vector2(190f, 42f);
                Image bimg = btnGo.AddComponent<Image>();
                bimg.color = new Color(0.14f, 0.56f, 0.08f, 1f);
                Outline btnOutline = btnGo.AddComponent<Outline>();
                btnOutline.effectColor = new Color(1f, 1f, 1f, 0.28f);
                btnOutline.effectDistance = new Vector2(1.2f, -1.2f);
                Button btn = btnGo.AddComponent<Button>();
                ShopEntry captured = entry;
                btn.onClick.AddListener(() => HandleBuyClicked(captured));
                Text btxt = MakeText(btnGo.transform, $"BUY ({entry.cost})", 16, Vector2.zero, new Vector2(178f, 38f), Color.white, font, TextAnchor.MiddleCenter);

                _rows.Add(new EntryRowUI { data = entry, buyButton = btn, buttonText = btxt, buttonBg = bimg });
            }

            // Clean spacious footer bar
            MakeActionButton(card.transform, "CLOSE  [E]", new Vector2(-340f, -382f), new Vector2(220f, 52f), new Color(0.20f, 0.22f, 0.24f, 1f), font, CloseShop);
            MakeActionButton(card.transform, "CLEAR ENCHANTS", new Vector2(-40f, -382f), new Vector2(250f, 52f), new Color(0.42f, 0.18f, 0.18f, 1f), font, () => { localEnchants?.ClearAllEnchants(); UiSfxPlayer.Instance?.PlayClick(); RefreshListState(); });
            MakeActionButton(card.transform, "READY FOR DUEL", new Vector2(300f, -382f), new Vector2(300f, 52f), new Color(0.14f, 0.62f, 0.08f, 1f), font, MarkReadyForDuel);
        }

        private static void AddSectionHeader(Transform parent, string title, Color color, Font font)
        {
            GameObject go = new GameObject($"Header_{title}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1080f, 28f);
            go.AddComponent<Image>().color = new Color(color.r, color.g, color.b, 0.10f);
            MakeText(go.transform, title, 15, new Vector2(-10f, 0f), new Vector2(1020f, 24f), color, font, TextAnchor.MiddleLeft);
        }

        private static Text MakeText(Transform parent, string txt, int size, Vector2 pos, Vector2 box, Color color, Font font, TextAnchor align)
        {
            GameObject go = new GameObject("Txt");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            Text t = go.AddComponent<Text>();
            t.text = txt;
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, size - 6);
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        private static void MakeActionButton(Transform parent, string label, Vector2 pos, Vector2 size, Color color, Font font, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            MakeText(go.transform, label, 15, Vector2.zero, size, Color.white, font, TextAnchor.MiddleCenter);
        }

        private void TryBindLocalPlayer()
        {
            PlayerSwordSkills[] all = FindObjectsByType<PlayerSwordSkills>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                NetworkObject net = all[i].GetComponent<NetworkObject>();
                if (net == null || !net.IsSpawned || net.IsOwner)
                {
                    localSkills = all[i];
                    localEnchants = all[i].GetComponent<SwordEnchantSystem>();
                    localWallet = all[i].GetComponent<CurrencyWallet>();
                    localCursor = all[i].GetComponent<CursorController>();
                    break;
                }
            }

            if (matchManager == null)
            {
                BindMatchManager(FindFirstObjectByType<NetworkMatchManager>());
            }
        }

        private void BindMatchManager(NetworkMatchManager mgr)
        {
            if (matchManager == mgr)
            {
                return;
            }

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
            }

            matchManager = mgr;
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandleMatchPhaseChanged;
                if (matchManager.IsSpawned)
                {
                    _lastObservedPhase = matchManager.CurrentPhase.Value;
                    _hasObservedPhase = true;
                }
            }
        }

        private void HandleMatchPhaseChanged(MatchPhase nextPhase)
        {
            bool leavingShop = _hasObservedPhase &&
                               (_lastObservedPhase == MatchPhase.Shop || _lastObservedPhase == MatchPhase.WaitingForOpponent) &&
                               (nextPhase != MatchPhase.Shop && nextPhase != MatchPhase.WaitingForOpponent);
            _lastObservedPhase = nextPhase;
            _hasObservedPhase = true;

            if (_isOpen && (leavingShop || nextPhase == MatchPhase.DuelCountdown || nextPhase == MatchPhase.PvP || nextPhase == MatchPhase.Lobby || nextPhase == MatchPhase.MatchOver))
            {
                ForceCloseWithoutRelocking();
            }
        }
    }
}
