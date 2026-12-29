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
    /// Pre-Duel Safe Shop Hub: players stand near the shop pedestal (no PvP damage is allowed
    /// during MatchPhase.Shop / WaitingForOpponent via NetworkSkillSync!) and press E (or click Ready)
    /// to buy Special Sword Skills (1/2/3) and Sword Enchants (Fire, Slow, Lightning, Lifesteal, Bleed, GuardBreaker)
    /// using Classic Green Monster Cans! Includes a built-in zero-asset dark-neon shop UI overlay.
    /// </summary>
    public class PreDuelSafeShopZone : MonoBehaviour
    {
        [Header("Prices (Classic Green Cans)")]
        [SerializeField] private int thrustCost = 10;
        [SerializeField] private int spinCost = 12;
        [SerializeField] private int leapCost = 12;
        [SerializeField] private int fireCost = 10;
        [SerializeField] private int slowCost = 8;
        [SerializeField] private int lightningCost = 14;
        [SerializeField] private int lifestealCost = 10;
        [SerializeField] private int bleedCost = 10;
        [SerializeField] private int guardBreakerCost = 12;

        [Header("Trigger Settings")]
        [SerializeField] private bool openAutomaticallyOnEnter = false;
        [SerializeField] private float interactRange = 4.5f;

        [Header("References (Auto-resolved for local player)")]
        [SerializeField] private PlayerSwordSkills localSkills;
        [SerializeField] private SwordEnchantSystem localEnchants;
        [SerializeField] private CurrencyWallet localWallet;
        [SerializeField] private CursorController localCursor;
        [SerializeField] private NetworkMatchManager matchManager;

        private GameObject _shopPanel;
        private Text _balanceText;
        private Text _hintText;
        private bool _isOpen;
        private bool _playerInRange;

        private void Start()
        {
            BuildQuickShopUi();
            _shopPanel.SetActive(false);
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

            float dist = Vector3.Distance(localSkills.transform.position, transform.position);
            bool inRange = dist <= interactRange;

            if (inRange && !_playerInRange && openAutomaticallyOnEnter && !_isOpen)
            {
                OpenShop();
            }

            _playerInRange = inRange;
            if (_hintText != null)
            {
                _hintText.gameObject.SetActive(inRange && !_isOpen);
            }

            if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (_isOpen) CloseShop();
                else OpenShop();
            }

            if (_isOpen && _balanceText != null && localWallet != null)
            {
                _balanceText.text = $"CLASSIC CANS: {localWallet.ClassicCans}";
            }
        }

        public void OpenShop()
        {
            TryBindLocalPlayer();
            _isOpen = true;
            _shopPanel.SetActive(true);
            localCursor?.SetGameplayInputActive(false);
        }

        public void CloseShop()
        {
            _isOpen = false;
            _shopPanel.SetActive(false);
            localCursor?.SetGameplayInputActive(true);
        }

        private void BuySkill(SwordSkillId id, int cost)
        {
            if (localSkills == null || localSkills.IsSkillUnlocked(id)) return;
            if (localWallet != null && !localWallet.TrySpend(cost)) return;
            localSkills.UnlockSkill(id);
        }

        private void BuyEnchant(SwordEnchantType type, int cost)
        {
            if (localEnchants == null || localEnchants.ActiveEnchant == type) return;
            if (localWallet != null && !localWallet.TrySpend(cost)) return;
            localEnchants.SetActiveEnchant(type);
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

        private void BuildQuickShopUi()
        {
            GameObject canvasGo = new GameObject("SafeShopHud_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            canvasGo.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Interact hint
            GameObject hintGo = new GameObject("ShopHint");
            hintGo.transform.SetParent(canvasGo.transform, false);
            RectTransform hrt = hintGo.AddComponent<RectTransform>();
            hrt.anchoredPosition = new Vector2(0f, -140f);
            hrt.sizeDelta = new Vector2(360f, 44f);
            _hintText = hintGo.AddComponent<Text>();
            _hintText.text = "[E] OPEN ABILITY SHOP";
            _hintText.font = font;
            _hintText.fontSize = 22;
            _hintText.fontStyle = FontStyle.Bold;
            _hintText.color = new Color(0.267f, 1f, 0.102f, 1f);
            _hintText.alignment = TextAnchor.MiddleCenter;
            _hintText.gameObject.SetActive(false);

            // Shop modal panel
            _shopPanel = new GameObject("SafeShopPanel");
            _shopPanel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = _shopPanel.AddComponent<RectTransform>();
            prt.sizeDelta = new Vector2(760f, 520f);
            Image bg = _shopPanel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.055f, 0.96f);
            Outline outline = _shopPanel.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            AddLabel(_shopPanel.transform, "SAFE SHOP HUB — SPECIAL ABILITIES", 26, new Vector2(0f, 222f), new Vector2(700f, 36f), new Color(0.267f, 1f, 0.102f, 1f), font);
            _balanceText = AddLabel(_shopPanel.transform, "CLASSIC CANS: 0", 19, new Vector2(0f, 186f), new Vector2(400f, 30f), Color.white, font);

            // Left column: Active Sword Skills (1, 2, 3)
            AddLabel(_shopPanel.transform, "SWORD SKILLS (KEYS 1 / 2 / 3)", 16, new Vector2(-180f, 140f), new Vector2(320f, 26f), new Color(1f, 0.85f, 0.35f, 1f), font);
            AddButton(_shopPanel.transform, $"[1] Dash Thrust ({thrustCost} Cans)", new Vector2(-180f, 88f), font, () => BuySkill(SwordSkillId.DashThrust, thrustCost));
            AddButton(_shopPanel.transform, $"[2] Whirlwind Spin ({spinCost} Cans)", new Vector2(-180f, 28f), font, () => BuySkill(SwordSkillId.WhirlwindSpin, spinCost));
            AddButton(_shopPanel.transform, $"[3] Leap Slam ({leapCost} Cans)", new Vector2(-180f, -32f), font, () => BuySkill(SwordSkillId.LeapSlam, leapCost));

            // Right column: Sword Enchants (with Cooldowns!)
            AddLabel(_shopPanel.transform, "SWORD ENCHANTS (1 ACTIVE)", 16, new Vector2(180f, 140f), new Vector2(320f, 26f), new Color(0.62f, 0.31f, 0.87f, 1f), font);
            AddButton(_shopPanel.transform, $"Fire • Burn 8dmg / CD 6s ({fireCost})", new Vector2(180f, 94f), font, () => BuyEnchant(SwordEnchantType.Fire, fireCost));
            AddButton(_shopPanel.transform, $"Slow • -35% 1s / CD 5s ({slowCost})", new Vector2(180f, 44f), font, () => BuyEnchant(SwordEnchantType.Slow, slowCost));
            AddButton(_shopPanel.transform, $"Lightning • 2s/20dmg / CD 10s ({lightningCost})", new Vector2(180f, -6f), font, () => BuyEnchant(SwordEnchantType.Lightning, lightningCost));
            AddButton(_shopPanel.transform, $"Lifesteal • 20% / CD 4s ({lifestealCost})", new Vector2(180f, -56f), font, () => BuyEnchant(SwordEnchantType.Lifesteal, lifestealCost));
            AddButton(_shopPanel.transform, $"Bleed • 9dmg / CD 7s ({bleedCost})", new Vector2(180f, -106f), font, () => BuyEnchant(SwordEnchantType.Bleed, bleedCost));
            AddButton(_shopPanel.transform, $"Guard Breaker / CD 8s ({guardBreakerCost})", new Vector2(180f, -156f), font, () => BuyEnchant(SwordEnchantType.GuardBreaker, guardBreakerCost));

            AddButton(_shopPanel.transform, "CLOSE [E]", new Vector2(-180f, -210f), font, CloseShop, new Color(0.24f, 0.25f, 0.26f, 1f));
            AddButton(_shopPanel.transform, "READY FOR DUEL", new Vector2(180f, -210f), font, MarkReadyForDuel, new Color(0.14f, 0.62f, 0.08f, 1f));
        }

        private static Text AddLabel(Transform parent, string txt, int size, Vector2 pos, Vector2 box, Color color, Font font)
        {
            GameObject go = new GameObject("Label");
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
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        private static void AddButton(Transform parent, string label, Vector2 pos, Font font, UnityEngine.Events.UnityAction onClick, Color? bgColor = null)
        {
            GameObject go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(320f, 42f);
            Image img = go.AddComponent<Image>();
            img.color = bgColor ?? new Color(0.12f, 0.14f, 0.13f, 1f);
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            AddLabel(go.transform, label, 14, Vector2.zero, new Vector2(310f, 38f), Color.white, font);
        }
    }
}
