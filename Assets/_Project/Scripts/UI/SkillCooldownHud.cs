using MonsterKnight.Combat;
using MonsterKnight.Network;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Self-contained procedural uGUI Skill & Sword Enchant Cooldown HUD (zero external assets required).
    /// Styled in Monster Dark (#0D0F0E) + Neon Green (#44FF1A).
    /// Displays [1] THRUST, [2] SPIN, [3] SLAM (LOCKED / READY / exact remaining seconds + fill bar)
    /// and the active Sword Enchant with its LIVE cooldown readout (e.g. "LIGHTNING 6.4s" or "READY").
    /// </summary>
    public class SkillCooldownHud : MonoBehaviour
    {
        [Header("Optional Manual Binding (Auto-finds local player if empty)")]
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private SwordEnchantSystem enchantSystem;

        [Header("Layout")]
        [SerializeField] private Vector2 bottomOffset = new Vector2(0f, 24f);
        [SerializeField] private bool showEvenWhenLocked = true;

        private struct SlotUI
        {
            public Image bg;
            public Image fill;
            public Text keyText;
            public Text titleText;
            public Text statusText;
        }

        private Canvas _canvas;
        private SlotUI _slot1;
        private SlotUI _slot2;
        private SlotUI _slot3;
        private SlotUI _enchantSlot;
        private float _rebindTimer;

        private static readonly Color BgDark = new Color(0.05f, 0.06f, 0.055f, 0.88f);
        private static readonly Color NeonGreen = new Color(0.267f, 1f, 0.102f, 1f);
        private static readonly Color MutedGray = new Color(0.55f, 0.58f, 0.60f, 1f);
        private static readonly Color LockedBg = new Color(0.07f, 0.07f, 0.08f, 0.60f);

        private void Start()
        {
            BuildHudCanvas();
            TryFindLocalPlayer();
        }

        private void Update()
        {
            if (swordSkills == null || enchantSystem == null)
            {
                _rebindTimer -= Time.deltaTime;
                if (_rebindTimer <= 0f)
                {
                    _rebindTimer = 0.5f;
                    TryFindLocalPlayer();
                }
            }

            RefreshSkillSlot(_slot1, SwordSkillId.DashThrust, "THRUST");
            RefreshSkillSlot(_slot2, SwordSkillId.WhirlwindSpin, "SPIN");
            RefreshSkillSlot(_slot3, SwordSkillId.LeapSlam, "SLAM");
            RefreshEnchantSlot();
        }

        private void RefreshSkillSlot(SlotUI slot, SwordSkillId id, string label)
        {
            if (slot.bg == null) return;

            if (swordSkills == null)
            {
                slot.bg.color = LockedBg;
                slot.fill.fillAmount = 0f;
                slot.statusText.text = "--";
                slot.statusText.color = MutedGray;
                return;
            }

            bool unlocked = swordSkills.IsSkillUnlocked(id);
            slot.bg.gameObject.SetActive(unlocked || showEvenWhenLocked);
            if (!unlocked)
            {
                slot.bg.color = LockedBg;
                slot.fill.fillAmount = 0f;
                slot.titleText.text = label;
                slot.titleText.color = MutedGray;
                slot.statusText.text = "LOCKED";
                slot.statusText.color = MutedGray;
                return;
            }

            float rem = swordSkills.GetCooldownRemaining(id);
            float max = Mathf.Max(0.01f, swordSkills.GetCooldown(id));
            slot.bg.color = BgDark;
            slot.titleText.text = label;
            slot.titleText.color = Color.white;

            if (rem <= 0.01f)
            {
                slot.fill.fillAmount = 1f;
                slot.fill.color = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.35f);
                slot.statusText.text = "READY";
                slot.statusText.color = NeonGreen;
            }
            else
            {
                slot.fill.fillAmount = Mathf.Clamp01(1f - (rem / max));
                slot.fill.color = new Color(1f, 0.72f, 0f, 0.30f);
                slot.statusText.text = $"{rem:0.0}s";
                slot.statusText.color = new Color(1f, 0.85f, 0.35f, 1f);
            }
        }

        private void RefreshEnchantSlot()
        {
            if (_enchantSlot.bg == null) return;

            if (enchantSystem == null || enchantSystem.ActiveEnchant == SwordEnchantType.None)
            {
                _enchantSlot.bg.color = LockedBg;
                _enchantSlot.fill.fillAmount = 0f;
                _enchantSlot.keyText.text = "E";
                _enchantSlot.titleText.text = "NO ENCHANT";
                _enchantSlot.titleText.color = MutedGray;
                _enchantSlot.statusText.text = "SHOP";
                _enchantSlot.statusText.color = MutedGray;
                return;
            }

            SwordEnchantType enchant = enchantSystem.ActiveEnchant;
            Color tint = SwordEnchantSystem.GetEnchantColor(enchant);
            float rem = enchantSystem.CooldownRemaining;
            float max = Mathf.Max(0.01f, enchantSystem.CooldownMax);

            _enchantSlot.bg.color = BgDark;
            _enchantSlot.keyText.text = "ON-HIT";
            _enchantSlot.keyText.color = tint;
            _enchantSlot.titleText.text = enchant.ToString().ToUpperInvariant();
            _enchantSlot.titleText.color = tint;

            if (rem <= 0.01f)
            {
                _enchantSlot.fill.fillAmount = 1f;
                _enchantSlot.fill.color = new Color(tint.r, tint.g, tint.b, 0.35f);
                _enchantSlot.statusText.text = "READY";
                _enchantSlot.statusText.color = tint;
            }
            else
            {
                _enchantSlot.fill.fillAmount = Mathf.Clamp01(1f - (rem / max));
                _enchantSlot.fill.color = new Color(tint.r, tint.g, tint.b, 0.22f);
                _enchantSlot.statusText.text = $"{rem:0.0}s";
                _enchantSlot.statusText.color = Color.white;
            }
        }

        private void TryFindLocalPlayer()
        {
            PlayerSwordSkills[] allSkills = FindObjectsByType<PlayerSwordSkills>(FindObjectsSortMode.None);
            for (int i = 0; i < allSkills.Length; i++)
            {
                NetworkKnightOwner owner = allSkills[i].GetComponent<NetworkKnightOwner>();
                if (owner == null || !owner.IsSpawned || owner.IsOwner)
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
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 25;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject bar = new GameObject("SkillBar");
            bar.transform.SetParent(canvasGo.transform, false);
            RectTransform barRect = bar.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = bottomOffset;
            barRect.sizeDelta = new Vector2(580f, 78f);

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _slot1 = CreateSlot(bar.transform, "1", "THRUST", 122f, font);
            _slot2 = CreateSlot(bar.transform, "2", "SPIN", 122f, font);
            _slot3 = CreateSlot(bar.transform, "3", "SLAM", 122f, font);
            _enchantSlot = CreateSlot(bar.transform, "ON-HIT", "NO ENCHANT", 164f, font);
        }

        private static SlotUI CreateSlot(Transform parent, string key, string title, float width, Font font)
        {
            GameObject go = new GameObject($"Slot_{title}");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, 72f);

            Image bg = go.AddComponent<Image>();
            bg.color = BgDark;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject fillGo = new GameObject("CooldownFill");
            fillGo.transform.SetParent(go.transform, false);
            RectTransform frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fill = fillGo.AddComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.color = new Color(NeonGreen.r, NeonGreen.g, NeonGreen.b, 0.3f);

            Text keyText = CreateText(go.transform, "Key", key, 13, font, new Vector2(0f, 18f), new Vector2(width - 10f, 20f), NeonGreen, TextAnchor.MiddleCenter);
            Text titleText = CreateText(go.transform, "Title", title, 14, font, new Vector2(0f, 0f), new Vector2(width - 10f, 22f), Color.white, TextAnchor.MiddleCenter);
            Text statusText = CreateText(go.transform, "Status", "READY", 13, font, new Vector2(0f, -19f), new Vector2(width - 10f, 20f), NeonGreen, TextAnchor.MiddleCenter);

            return new SlotUI { bg = bg, fill = fill, keyText = keyText, titleText = titleText, statusText = statusText };
        }

        private static Text CreateText(Transform parent, string name, string text, int size, Font font, Vector2 pos, Vector2 box, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            Text t = go.AddComponent<Text>();
            t.text = text;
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
    }
}
