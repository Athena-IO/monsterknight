using System;
using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Network;
using MonsterKnight.Player;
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

        [Header("Optional References (Auto-resolved)")]
        [SerializeField] private PlayerSwordSkills localSkills;
        [SerializeField] private SwordEnchantSystem localEnchants;
        [SerializeField] private CurrencyWallet localWallet;
        [SerializeField] private CursorController localCursor;
        [SerializeField] private NetworkMatchManager matchManager;

        private readonly List<EntryRowUI> _rows = new List<EntryRowUI>();
        private GameObject _panel;
        private Text _hintText;
        private Text _balanceText;
        private bool _isOpen;
        private bool _inRange;

        public bool IsOpen => _isOpen;

        private void Start()
        {
            BuildMerchantListUi();
            _panel.SetActive(false);
        }

        private void Update()
        {
            if (localSkills == null)
            {
                TryBindLocalPlayer();
            }

            if (localSkills == null)
            {
                return;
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
            if (_hintText != null)
            {
                _hintText.gameObject.SetActive(_inRange && !_isOpen);
            }

            if (_inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (_isOpen) CloseShop();
                else OpenShop();
            }

            if (_isOpen)
            {
                RefreshListState();
            }
        }

        public void OpenShop()
        {
            TryBindLocalPlayer();
            _isOpen = true;
            _panel.SetActive(true);
            localCursor?.SetGameplayInputActive(false);
            RefreshListState();
        }

        public void CloseShop()
        {
            if (!_isOpen) return;
            _isOpen = false;
            if (_panel != null) _panel.SetActive(false);
            localCursor?.SetGameplayInputActive(true);
        }

        public void ForceCloseWithoutRelocking()
        {
            _isOpen = false;
            if (_panel != null) _panel.SetActive(false);
        }

        private void HandleBuyClicked(ShopEntry entry)
        {
            if (localWallet == null)
            {
                TryBindLocalPlayer();
            }

            if (entry.isSkill)
            {
                if (localSkills == null || localSkills.IsSkillUnlocked(entry.skillId)) return;
                if (localWallet != null && !localWallet.TrySpend(entry.cost)) return;
                localSkills.UnlockSkill(entry.skillId);
            }
            else
            {
                if (localEnchants == null || localEnchants.ActiveEnchant == entry.enchantType) return;
                if (localWallet != null && !localWallet.TrySpend(entry.cost)) return;
                localEnchants.SetActiveEnchant(entry.enchantType);
            }

            RefreshListState();
        }

        private void MarkReadyForDuel()
        {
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
            if (_balanceText != null)
            {
                _balanceText.text = $"CLASSIC CANS: {cans}";
            }

            for (int i = 0; i < _rows.Count; i++)
            {
                EntryRowUI row = _rows[i];
                bool owned = row.data.isSkill
                    ? (localSkills != null && localSkills.IsSkillUnlocked(row.data.skillId))
                    : (localEnchants != null && localEnchants.ActiveEnchant == row.data.enchantType);

                bool canAfford = cans >= row.data.cost || localWallet == null;

                if (owned)
                {
                    row.buttonText.text = row.data.isSkill ? "OWNED" : "EQUIPPED";
                    row.buttonBg.color = new Color(0.16f, 0.36f, 0.16f, 1f);
                    row.buyButton.interactable = false;
                }
                else if (canAfford)
                {
                    row.buttonText.text = $"BUY ({row.data.cost})";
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
            return new List<ShopEntry>
            {
                new ShopEntry { isSkill = true, skillId = SwordSkillId.DashThrust, keyTag = "[KEY 1]", title = "Dash Thrust", description = "Dash forward with sword straight ahead. 26 DMG (1.45x) • CD 5s", cost = thrustCost, accentColor = new Color(0.267f, 1f, 0.102f, 1f) },
                new ShopEntry { isSkill = true, skillId = SwordSkillId.WhirlwindSpin, keyTag = "[KEY 2]", title = "Whirlwind Spin", description = "Raise arms overhead, then spin 360° for 2.6s. 8 DMG/tick AoE • CD 11s", cost = spinCost, accentColor = new Color(0.267f, 1f, 0.102f, 1f) },
                new ShopEntry { isSkill = true, skillId = SwordSkillId.LeapSlam, keyTag = "[KEY 3]", title = "Leap Slam", description = "Jump forward and slam down in AoE (3.2m) + knockback. 40 DMG • CD 9s", cost = leapCost, accentColor = new Color(1f, 0.722f, 0f, 1f) },

                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Fire, keyTag = "ON-HIT", title = "Fire (Burn)", description = "Ignites target: 2 DMG every 0.5s for 2s (8 DMG total) • CD 6s", cost = fireCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.Fire) },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Slow, keyTag = "ON-HIT", title = "Slow (Frost)", description = "Slows walk speed by -35% for 1.0s (Dash still allowed!) • CD 5s", cost = slowCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.Slow) },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Lightning, keyTag = "ON-HIT", title = "Lightning Strike", description = "Marks target: strikes after 2.0s delay for 20 DMG (blockable) • CD 10s", cost = lightningCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.Lightning) },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Lifesteal, keyTag = "ON-HIT", title = "Lifesteal", description = "Heals 20% of unblocked damage dealt (capped at Max HP) • CD 4s", cost = lifestealCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.Lifesteal) },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.Bleed, keyTag = "ON-HIT", title = "Bleed", description = "Deep wound: 3 DMG every 1.0s for 3s (9 DMG total) • CD 7s", cost = bleedCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.Bleed) },
                new ShopEntry { isSkill = false, enchantType = SwordEnchantType.GuardBreaker, keyTag = "ON-HIT", title = "Guard Breaker", description = "Cuts enemy Block mitigation (-75% -> -45%). Ignored by Parry • CD 8s", cost = guardBreakerCost, accentColor = SwordEnchantSystem.GetEnchantColor(SwordEnchantType.GuardBreaker) }
            };
        }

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

            // Proximity prompt
            GameObject hintGo = new GameObject("InteractHint");
            hintGo.transform.SetParent(canvasGo.transform, false);
            RectTransform hrt = hintGo.AddComponent<RectTransform>();
            hrt.anchoredPosition = new Vector2(0f, -150f);
            hrt.sizeDelta = new Vector2(460f, 44f);
            _hintText = hintGo.AddComponent<Text>();
            _hintText.text = $"[E] {npcDisplayName}";
            _hintText.font = font;
            _hintText.fontSize = 22;
            _hintText.fontStyle = FontStyle.Bold;
            _hintText.color = new Color(0.267f, 1f, 0.102f, 1f);
            _hintText.alignment = TextAnchor.MiddleCenter;
            _hintText.gameObject.SetActive(false);

            // Main modal panel
            _panel = new GameObject("MerchantListPanel");
            _panel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = _panel.AddComponent<RectTransform>();
            prt.sizeDelta = new Vector2(820f, 700f);
            Image bg = _panel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.055f, 0.96f);
            Outline outline = _panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            MakeText(_panel.transform, npcDisplayName, 26, new Vector2(0f, 314f), new Vector2(760f, 34f), new Color(0.267f, 1f, 0.102f, 1f), font, TextAnchor.MiddleCenter);
            _balanceText = MakeText(_panel.transform, "CLASSIC CANS: 0", 18, new Vector2(0f, 280f), new Vector2(420f, 26f), Color.white, font, TextAnchor.MiddleCenter);

            // Scrollable vertical list container
            GameObject listRoot = new GameObject("ItemsList");
            listRoot.transform.SetParent(_panel.transform, false);
            RectTransform lrt = listRoot.AddComponent<RectTransform>();
            lrt.anchoredPosition = new Vector2(0f, -10f);
            lrt.sizeDelta = new Vector2(770f, 520f);
            VerticalLayoutGroup vlg = listRoot.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _rows.Clear();
            List<ShopEntry> catalog = GetCatalog();
            for (int i = 0; i < catalog.Count; i++)
            {
                ShopEntry entry = catalog[i];
                GameObject rowGo = new GameObject($"Row_{entry.title}");
                rowGo.transform.SetParent(listRoot.transform, false);
                RectTransform rrt = rowGo.AddComponent<RectTransform>();
                rrt.sizeDelta = new Vector2(760f, 50f);
                Image rowBg = rowGo.AddComponent<Image>();
                rowBg.color = new Color(0.09f, 0.11f, 0.10f, 0.95f);

                // Colored left accent stripe
                GameObject stripe = new GameObject("Accent");
                stripe.transform.SetParent(rowGo.transform, false);
                RectTransform srt = stripe.AddComponent<RectTransform>();
                srt.anchorMin = new Vector2(0f, 0f);
                srt.anchorMax = new Vector2(0f, 1f);
                srt.pivot = new Vector2(0f, 0.5f);
                srt.sizeDelta = new Vector2(7f, 0f);
                Image simg = stripe.AddComponent<Image>();
                simg.color = entry.accentColor;

                MakeText(rowGo.transform, $"{entry.keyTag}  {entry.title}", 15, new Vector2(-130f, 11f), new Vector2(460f, 22f), entry.accentColor, font, TextAnchor.MiddleLeft);
                MakeText(rowGo.transform, entry.description, 12, new Vector2(-105f, -11f), new Vector2(510f, 22f), new Color(0.86f, 0.88f, 0.90f, 1f), font, TextAnchor.MiddleLeft);

                // Buy Button
                GameObject btnGo = new GameObject("BuyBtn");
                btnGo.transform.SetParent(rowGo.transform, false);
                RectTransform brt = btnGo.AddComponent<RectTransform>();
                brt.anchoredPosition = new Vector2(290f, 0f);
                brt.sizeDelta = new Vector2(150f, 36f);
                Image bimg = btnGo.AddComponent<Image>();
                bimg.color = new Color(0.14f, 0.56f, 0.08f, 1f);
                Button btn = btnGo.AddComponent<Button>();
                ShopEntry captured = entry;
                btn.onClick.AddListener(() => HandleBuyClicked(captured));
                Text btxt = MakeText(btnGo.transform, $"BUY ({entry.cost})", 13, Vector2.zero, new Vector2(142f, 34f), Color.white, font, TextAnchor.MiddleCenter);

                _rows.Add(new EntryRowUI { data = entry, buyButton = btn, buttonText = btxt, buttonBg = bimg });
            }

            // Bottom buttons
            MakeActionButton(_panel.transform, "CLOSE [E]", new Vector2(-180f, -312f), new Vector2(240f, 42f), new Color(0.24f, 0.25f, 0.27f, 1f), font, CloseShop);
            MakeActionButton(_panel.transform, "READY FOR DUEL", new Vector2(180f, -312f), new Vector2(260f, 42f), new Color(0.14f, 0.62f, 0.08f, 1f), font, MarkReadyForDuel);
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
                matchManager = FindFirstObjectByType<NetworkMatchManager>();
            }
        }
    }
}
