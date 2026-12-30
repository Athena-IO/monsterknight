using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Match;
using MonsterKnight.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Clean, zero-overlap bottom-center Skill & Enchant HUD:
    /// - EXACTLY 1 large Skill button ([1] THRUST / SPIN / SLAM) showing READY / exact cooldown seconds.
    /// - Up to 3 compact Enchant pills beside it (e.g. FIRE 4.2s, SLOW READY, LIGHTNING 8.1s).
    /// Uses explicit LayoutElements and non-overlapping anchor bands so nothing collides at 720p or 1080p!
    /// </summary>
    public class SkillCooldownHud : MonoBehaviour
    {
        [Header("Optional Manual Binding (Auto-finds local player)")]
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private SwordEnchantSystem enchantSystem;

        [Header("Layout")]
        [SerializeField] private Vector2 bottomOffset = new Vector2(0f, 22f);

        private struct SlotUI
        {
            public GameObject root;
            public Image bg;
            public Image fill;
            public Outline outline;
            public Text keyText;
            public Text titleText;
            public Text statusText;
        }

        private static SkillCooldownHud _activeInstance;

        private SlotUI _skillSlot;
        private readonly SlotUI[] _enchantSlots = new SlotUI[SwordEnchantSystem.MaxActiveEnchants];
        private GameObject _barRoot;
        private readonly UiModalGuard _modalGuard = new UiModalGuard();
        private float _rebindTimer;
        private bool _isDuplicate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance()
        {
            _activeInstance = null;
        }

        private static readonly Color BgDark = new Color(0.045f, 0.058f, 0.050f, 0.92f);
        private static readonly Color EmptyBg = new Color(0.055f, 0.062f, 0.058f, 0.55f);
        private static readonly Color NeonGreen = new Color(0.267f, 1f, 0.102f, 1f);
        private static readonly Color Amber = new Color(1f, 0.78f, 0.25f, 1f);
        private static readonly Color MutedGray = new Color(0.58f, 0.63f, 0.60f, 1f);

        private void Awake()
        {
            if (_activeInstance != null && _activeInstance != this)
            {
                _isDuplicate = true;
                enabled = false;
                return;
            }

            _activeInstance = this;
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
            {
                _activeInstance = null;
            }
        }

        private void Start()
        {
            if (_isDuplicate) return;
            _modalGuard.CacheReferences();
            BuildHudCanvas();
            TryFindLocalPlayer();
        }

        private void Update()
        {
            if (_isDuplicate || _barRoot == null) return;

            bool hideForPhase = NetworkMatchManager.Instance != null &&
                                NetworkMatchManager.Instance.IsSpawned &&
                                (NetworkMatchManager.Instance.CurrentPhase.Value == MatchPhase.Lobby ||
                                 NetworkMatchManager.Instance.CurrentPhase.Value == MatchPhase.MatchOver);
            bool shouldShow = !hideForPhase && !_modalGuard.IsAnyModalVisible();
            if (_barRoot.activeSelf != shouldShow)
            {
                _barRoot.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            if (swordSkills == null || enchantSystem == null)
            {
                _rebindTimer -= Time.deltaTime;
                if (_rebindTimer <= 0f)
                {
                    _rebindTimer = 0.5f;
                    TryFindLocalPlayer();
                }
            }

            RefreshSingleSkillSlot();
            RefreshEnchantPills();
        }

        private void RefreshSingleSkillSlot()
        {
            SwordSkillId equipped = swordSkills != null ? swordSkills.EquippedSkill : SwordSkillId.None;

            if (equipped == SwordSkillId.None)
            {
                _skillSlot.bg.color = EmptyBg;
                _skillSlot.outline.effectColor = new Color(MutedGray.r, MutedGray.g, MutedGray.b, 0.35f);
                ApplyBarFill(_skillSlot.fill, 0f);
                _skillSlot.keyText.text = "KEY [1]";
                _skillSlot.keyText.color = MutedGray;
                _skillSlot.titleText.text = "NO SKILL";
                _skillSlot.titleText.color = MutedGray;
                _skillSlot.statusText.text = "BUY AT SHOP";
                _skillSlot.statusText.color = MutedGray;
                return;
            }

            string label = equipped switch
            {
                SwordSkillId.DashThrust => "DASH THRUST",
                SwordSkillId.WhirlwindSpin => "WHIRLWIND",
                SwordSkillId.LeapSlam => "LEAP SLAM",
                _ => "SKILL"
            };

            float rem = swordSkills.GetCooldownRemaining(equipped);
            float max = Mathf.Max(0.01f, swordSkills.GetCooldown(equipped));

            _skillSlot.bg.color = BgDark;
            _skillSlot.keyText.text = "KEY [1]";
            _skillSlot.keyText.color = NeonGreen;
            _skillSlot.titleText.text = label;
            _skillSlot.titleText.color = Color.white;

            if (rem <= 0.01f)
            {
                _skillSlot.outline.effectColor = NeonGreen;
                ApplyBarFill(_skillSlot.fill, 1f);
                _skillSlot.fill.color = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.28f);
                _skillSlot.statusText.text = "READY";
                _skillSlot.statusText.color = NeonGreen;
            }
            else
            {
                _skillSlot.outline.effectColor = new Color(Amber.r, Amber.g, Amber.b, 0.75f);
                ApplyBarFill(_skillSlot.fill, Mathf.Clamp01(1f - (rem / max)));
                _skillSlot.fill.color = new Color(Amber.r, Amber.g, Amber.b, 0.22f);
                _skillSlot.statusText.text = $"{rem:0.0}s";
                _skillSlot.statusText.color = Amber;
            }
        }

        private void RefreshEnchantPills()
        {
            IReadOnlyList<SwordEnchantType> list = enchantSystem != null ? enchantSystem.EquippedEnchants : null;
            int count = list != null ? list.Count : 0;

            for (int i = 0; i < _enchantSlots.Length; i++)
            {
                SlotUI slot = _enchantSlots[i];
                if (i >= count)
                {
                    // Compact sleek empty placeholder pill
                    slot.bg.color = EmptyBg;
                    slot.outline.effectColor = new Color(MutedGray.r, MutedGray.g, MutedGray.b, 0.22f);
                    ApplyBarFill(slot.fill, 0f);
                    slot.keyText.text = $"ENCHANT {i + 1}";
                    slot.keyText.color = new Color(MutedGray.r, MutedGray.g, MutedGray.b, 0.65f);
                    slot.titleText.text = "EMPTY";
                    slot.titleText.color = new Color(MutedGray.r, MutedGray.g, MutedGray.b, 0.55f);
                    slot.statusText.text = "---";
                    slot.statusText.color = new Color(MutedGray.r, MutedGray.g, MutedGray.b, 0.45f);
                    continue;
                }

                SwordEnchantType enchant = list[i];
                Color tint = SwordEnchantSystem.GetEnchantColor(enchant);
                float rem = enchantSystem.GetEnchantCooldownRemaining(enchant);
                float max = Mathf.Max(0.01f, enchantSystem.GetCooldownForEnchant(enchant));

                slot.bg.color = BgDark;
                slot.outline.effectColor = new Color(tint.r, tint.g, tint.b, rem <= 0.01f ? 0.90f : 0.40f);
                slot.keyText.text = "ON-HIT";
                slot.keyText.color = tint;
                slot.titleText.text = FormatEnchantShortName(enchant);
                slot.titleText.color = Color.white;

                if (rem <= 0.01f)
                {
                    ApplyBarFill(slot.fill, 1f);
                    slot.fill.color = new Color(tint.r, tint.g, tint.b, 0.26f);
                    slot.statusText.text = "READY";
                    slot.statusText.color = tint;
                }
                else
                {
                    ApplyBarFill(slot.fill, Mathf.Clamp01(1f - (rem / max)));
                    slot.fill.color = new Color(tint.r, tint.g, tint.b, 0.16f);
                    slot.statusText.text = $"{rem:0.0}s";
                    slot.statusText.color = Color.white;
                }
            }
        }

        private static void ApplyBarFill(Image fillImage, float ratio)
        {
            if (fillImage == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(ratio);
            if (fillImage.type == Image.Type.Filled && fillImage.sprite != null)
            {
                fillImage.fillAmount = clamped;
                return;
            }

            RectTransform rt = fillImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(clamped, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static string FormatEnchantShortName(SwordEnchantType type)
        {
            return type switch
            {
                SwordEnchantType.GuardBreaker => "BREAK",
                SwordEnchantType.Lightning => "BOLT",
                SwordEnchantType.Lifesteal => "LEECH",
                _ => type.ToString().ToUpperInvariant()
            };
        }

        private void TryFindLocalPlayer()
        {
            PlayerSwordSkills[] allSkills = FindObjectsByType<PlayerSwordSkills>(FindObjectsSortMode.None);
            for (int i = 0; i < allSkills.Length; i++)
            {
                NetworkObject netObj = allSkills[i].GetComponent<NetworkObject>();
                if (netObj == null || !netObj.IsSpawned || netObj.IsOwner)
                {
                    swordSkills = allSkills[i];
                    enchantSystem = allSkills[i].GetComponent<SwordEnchantSystem>();
                    return;
                }
            }
        }

        private void BuildHudCanvas()
        {
            GameObject canvasGo = new GameObject("SkillCooldownHud_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Main horizontal bar anchored bottom-center with strict LayoutElements (ZERO overlap!)
            GameObject bar = new GameObject("SkillAndEnchantsBar");
            _barRoot = bar;
            bar.transform.SetParent(canvasGo.transform, false);
            RectTransform barRect = bar.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = bottomOffset;
            barRect.sizeDelta = new Vector2(720f, 90f);

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.LowerCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Single prominent Active Skill box (224 x 84)
            _skillSlot = CreateSlot(bar.transform, "ActiveSkill", 224f, 84f, font, 13, 18, 15);

            // 2. Crisp visual gap between Skill and the 3 Enchant pills
            GameObject spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            LayoutElement spLe = spacer.AddComponent<LayoutElement>();
            spLe.preferredWidth = 14f;
            spLe.preferredHeight = 10f;

            // 3. Up to 3 compact Enchant pills (126 x 68 each)
            for (int i = 0; i < _enchantSlots.Length; i++)
            {
                _enchantSlots[i] = CreateSlot(bar.transform, $"Enchant_{i + 1}", 126f, 68f, font, 10, 15, 13);
            }
        }

        private static SlotUI CreateSlot(Transform parent, string name, float width, float height, Font font, int keySize, int titleSize, int statusSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.minWidth = width;
            le.minHeight = height;

            Image bg = go.AddComponent<Image>();
            bg.color = BgDark;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.65f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // Progress fill overlay
            GameObject fillGo = new GameObject("CooldownFill");
            fillGo.transform.SetParent(go.transform, false);
            RectTransform frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fill = fillGo.AddComponent<Image>();
            // Use anchor-based horizontal scaling (works cleanly with null sprite in Unity uGUI!)
            fill.type = Image.Type.Simple;
            fill.color = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.25f);
            fill.raycastTarget = false;

            // Strict non-overlapping normalized vertical bands:
            // Top band (0.68..0.95) -> Key tag
            // Mid band (0.34..0.70) -> Title
            // Bot band (0.06..0.35) -> Status / Cooldown timer
            Text keyText = CreateBandText(go.transform, "Key", "", keySize, font, 0.68f, 0.95f, NeonGreen);
            Text titleText = CreateBandText(go.transform, "Title", "", titleSize, font, 0.34f, 0.70f, Color.white);
            Text statusText = CreateBandText(go.transform, "Status", "", statusSize, font, 0.06f, 0.35f, NeonGreen);

            return new SlotUI
            {
                root = go,
                bg = bg,
                fill = fill,
                outline = outline,
                keyText = keyText,
                titleText = titleText,
                statusText = statusText
            };
        }

        private static Text CreateBandText(Transform parent, string name, string text, int fontSize, Font font, float yMin, float yMax, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, yMin);
            rt.anchorMax = new Vector2(0.95f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 9;
            t.resizeTextMaxSize = fontSize;
            t.raycastTarget = false;

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.1f, -1.1f);
            return t;
        }
    }
}
