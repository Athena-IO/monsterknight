using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Zero-wall-of-text onboarding overlay showing compact keycap chips (WASD / LMB / RMB / SHIFT).
    /// Each hint highlights green when performed and smoothly fades out; once all 4 are done, the bar disappears.
    /// Automatically hides while blocking menus (MainMenu, Lobby, Draft, Shop, Pause, Winner) are active.
    /// </summary>
    public class ControlsHintOverlay : MonoBehaviour
    {
        public enum HintAction
        {
            Move = 0,
            Attack = 1,
            BlockParry = 2,
            Dash = 3
        }

        [Serializable]
        public class HintSlot
        {
            public HintAction action;
            public GameObject root;
            public Image chipBackground;
            public Outline chipBorder;
            public Text keyText;
            public Text actionText;

            [NonSerialized] public CanvasGroup canvasGroup;
            [NonSerialized] public bool isCompleted;
            [NonSerialized] public float fadeTimer;
            [NonSerialized] public string initialActionLabel;
        }

        [Header("Container & Slots")]
        [SerializeField] private GameObject barRoot;
        [SerializeField] private HintSlot[] slots = new HintSlot[4];

        [Header("Timing & Fade")]
        [SerializeField, Min(0.05f)] private float holdCompletedDuration = 0.45f;
        [SerializeField, Min(0.05f)] private float fadeOutDuration = 0.35f;

        [Header("Monster Dark Palette")]
        [SerializeField] private Color idleBorderColor = new Color(0.2667f, 1f, 0.102f, 0.45f);
        [SerializeField] private Color completedBorderColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color idleBgColor = new Color(0.0745f, 0.0902f, 0.0824f, 0.94f);
        [SerializeField] private Color completedBgColor = new Color(0.11f, 0.28f, 0.08f, 0.96f);
        [SerializeField] private Color idleTextColor = new Color(0.92f, 0.95f, 0.94f, 1f);
        [SerializeField] private Color completedTextColor = new Color(0.2667f, 1f, 0.102f, 1f);

        [Header("Behavior")]
        [SerializeField] private bool showOnStart = true;
        [SerializeField] private bool hideWhileMenusOpen = true;

        public bool AreAllCompleted { get; private set; }
        public bool IsBarVisible => barRoot != null && barRoot.activeInHierarchy && (_barCanvasGroup == null || _barCanvasGroup.alpha > 0.05f);

        private CanvasGroup _barCanvasGroup;
        private readonly UiModalGuard _modalGuard = new UiModalGuard();

        private void Awake()
        {
            if (barRoot == null)
            {
                barRoot = gameObject;
            }

            _barCanvasGroup = EnsureCanvasGroup(barRoot);
            if (_barCanvasGroup != null)
            {
                _barCanvasGroup.interactable = false;
                _barCanvasGroup.blocksRaycasts = false;
            }

            _modalGuard.CacheReferences();
            InitializeSlots();
        }

        private void Start()
        {
            if (showOnStart)
            {
                ResetHints();
            }
            else if (barRoot != null)
            {
                barRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (AreAllCompleted || barRoot == null)
            {
                return;
            }

            bool blocked = hideWhileMenusOpen && IsBlockedByModalUi();
            ApplyBarVisibility(!blocked);

            if (blocked)
            {
                return;
            }

            PollInputs();
            UpdateFades(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Restores all 4 keycap hints for a new player/sandbox run.
        /// </summary>
        public void ResetHints()
        {
            AreAllCompleted = false;
            bool blocked = hideWhileMenusOpen && IsBlockedByModalUi();
            ApplyBarVisibility(!blocked);

            if (slots == null)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                HintSlot slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                slot.isCompleted = false;
                slot.fadeTimer = 0f;

                if (slot.root != null)
                {
                    slot.root.SetActive(true);
                }

                if (slot.canvasGroup != null)
                {
                    slot.canvasGroup.alpha = 1f;
                }

                if (slot.chipBackground != null)
                {
                    slot.chipBackground.color = idleBgColor;
                }

                if (slot.chipBorder != null)
                {
                    slot.chipBorder.effectColor = idleBorderColor;
                }

                if (slot.actionText != null)
                {
                    if (!string.IsNullOrEmpty(slot.initialActionLabel))
                    {
                        slot.actionText.text = slot.initialActionLabel;
                    }

                    slot.actionText.color = idleTextColor;
                }
            }
        }

        /// <summary>
        /// Marks the specified <paramref name="action"/> hint complete and starts its fade-out animation.
        /// </summary>
        public void MarkCompleted(HintAction action)
        {
            if (slots == null)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                HintSlot slot = slots[i];
                if (slot == null || slot.action != action || slot.isCompleted)
                {
                    continue;
                }

                slot.isCompleted = true;
                slot.fadeTimer = 0f;

                if (slot.chipBackground != null)
                {
                    slot.chipBackground.color = completedBgColor;
                }

                if (slot.chipBorder != null)
                {
                    slot.chipBorder.effectColor = completedBorderColor;
                }

                if (slot.actionText != null)
                {
                    slot.actionText.text = "DONE";
                    slot.actionText.color = completedTextColor;
                }
            }
        }

        private void ApplyBarVisibility(bool visible)
        {
            if (barRoot != null && barRoot != gameObject && barRoot.activeSelf != visible)
            {
                barRoot.SetActive(visible);
            }

            if (_barCanvasGroup != null)
            {
                _barCanvasGroup.alpha = visible ? 1f : 0f;
            }
        }

        private void PollInputs()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed ||
                    kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed)
                {
                    MarkCompleted(HintAction.Move);
                }

                if (kb.leftShiftKey.wasPressedThisFrame || kb.leftShiftKey.isPressed ||
                    kb.rightShiftKey.wasPressedThisFrame || kb.rightShiftKey.isPressed)
                {
                    MarkCompleted(HintAction.Dash);
                }
            }

            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.isPressed)
                {
                    MarkCompleted(HintAction.Attack);
                }

                if (mouse.rightButton.wasPressedThisFrame || mouse.rightButton.isPressed)
                {
                    MarkCompleted(HintAction.BlockParry);
                }
            }
        }

        private void UpdateFades(float dt)
        {
            if (slots == null || slots.Length == 0)
            {
                return;
            }

            bool allFadedOut = true;
            float totalSlotDuration = holdCompletedDuration + fadeOutDuration;

            for (int i = 0; i < slots.Length; i++)
            {
                HintSlot slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                if (!slot.isCompleted)
                {
                    allFadedOut = false;
                    continue;
                }

                slot.fadeTimer += dt;
                if (slot.fadeTimer < holdCompletedDuration)
                {
                    allFadedOut = false;
                    continue;
                }

                float fadeProgress = Mathf.Clamp01((slot.fadeTimer - holdCompletedDuration) / fadeOutDuration);
                if (slot.canvasGroup != null)
                {
                    slot.canvasGroup.alpha = 1f - fadeProgress;
                }

                if (slot.fadeTimer < totalSlotDuration)
                {
                    allFadedOut = false;
                }
                else if (slot.root != null && slot.root.activeSelf)
                {
                    slot.root.SetActive(false);
                }
            }

            if (allFadedOut)
            {
                AreAllCompleted = true;
                ApplyBarVisibility(false);
            }
        }

        private void InitializeSlots()
        {
            if (slots == null)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                HintSlot slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                if (slot.root != null)
                {
                    slot.canvasGroup = EnsureCanvasGroup(slot.root);
                }

                if (slot.actionText != null && string.IsNullOrEmpty(slot.initialActionLabel))
                {
                    slot.initialActionLabel = slot.actionText.text;
                }
            }
        }

        private bool IsBlockedByModalUi()
        {
            return _modalGuard.IsAnyModalVisible();
        }

        private static CanvasGroup EnsureCanvasGroup(GameObject target)
        {
            if (target == null)
            {
                return null;
            }

            CanvasGroup existing = target.GetComponent<CanvasGroup>();
            return existing != null ? existing : target.AddComponent<CanvasGroup>();
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Reset & Show Hints")]
        private void DebugResetHints()
        {
            ResetHints();
            Debug.Log("[ControlsHintOverlay] Hints reset (WASD / LMB / RMB / SHIFT).", this);
        }

        [ContextMenu("Test/Complete Move")]
        private void DebugCompleteMove() => MarkCompleted(HintAction.Move);

        [ContextMenu("Test/Complete All")]
        private void DebugCompleteAll()
        {
            MarkCompleted(HintAction.Move);
            MarkCompleted(HintAction.Attack);
            MarkCompleted(HintAction.BlockParry);
            MarkCompleted(HintAction.Dash);
        }
#endif
    }
}
