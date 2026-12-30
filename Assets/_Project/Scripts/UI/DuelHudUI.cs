using System.Collections;
using MonsterKnight.Match;
using MonsterKnight.Network;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Minimal 1v1 PvP duel HUD: center Crosshair, MY HP bar, OPPONENT HP bar with opponent identity color,
    /// DASH cooldown bar (PlayerDash.OnDashCooldownChanged), and 3-2-1-FIGHT! countdown (PvPDuelCountdown.OnCountdownTick).
    /// </summary>
    public class DuelHudUI : MonoBehaviour
    {
        [Header("Root & Optional Direct Bindings")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private PvPDuelCountdown duelCountdown;
        [SerializeField] private NetworkPlayerHealth myHealth;
        [SerializeField] private NetworkPlayerHealth opponentHealth;

        [Header("1. Crosshair")]
        [SerializeField] private GameObject crosshairRoot;

        [Header("2. My HP (Green)")]
        [SerializeField] private Image myHpFillImage;
        [SerializeField] private Text myHpText;

        [Header("3. Opponent HP & Color Badge")]
        [SerializeField] private Image opponentColorBadge;
        [SerializeField] private Image opponentHpFillImage;
        [SerializeField] private Text opponentHpText;

        [Header("4. Dash Cooldown")]
        [SerializeField] private Image dashFillImage;
        [SerializeField] private Text dashText;
        [SerializeField] private Color dashReadyColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField] private Color dashCooldownColor = new Color(1f, 0.7216f, 0f, 1f);

        [Header("5. Countdown (3 - 2 - 1 - FIGHT!)")]
        [SerializeField] private Text countdownText;
        [SerializeField] private Color countdownNumberColor = new Color(1f, 0.7216f, 0f, 1f);
        [SerializeField] private Color fightTextColor = new Color(0.2667f, 1f, 0.102f, 1f);
        [SerializeField, Min(0.2f)] private float fightDisplayDuration = 1.0f;

        [Header("Sandbox Testing")]
        [SerializeField] private bool showOnStart = false;
        [SerializeField] private float previewMyHp = 100f;
        [SerializeField] private float previewMyMaxHp = 100f;
        [SerializeField] private float previewOpponentHp = 100f;
        [SerializeField] private float previewOpponentMaxHp = 100f;

        public bool IsVisible => hudRoot != null ? hudRoot.activeSelf : gameObject.activeSelf;
        public float MyHpRatio { get; private set; } = 1f;
        public float OpponentHpRatio { get; private set; } = 1f;
        public float DashFillRatio { get; private set; } = 1f;

        private bool _hasBeenToggledExternally;
        private Coroutine _hideFightRoutine;
        private Coroutine _countdownPulseRoutine;
        private Coroutine _debugSimulateRoutine;

        private void OnEnable()
        {
            SubscribeBindings();
        }

        private void Start()
        {
            if (_hasBeenToggledExternally)
            {
                return;
            }

            if (showOnStart)
            {
                Show();
                SetMyHp(previewMyHp, previewMyMaxHp);
                SetOpponentHp(previewOpponentHp, previewOpponentMaxHp);
                SetDashCooldown(0f, 1.5f);
                HideCountdown();
            }
            else
            {
                Hide();
            }
        }

        private void OnDisable()
        {
            UnsubscribeBindings();
            StopActiveRoutines();
        }

        public void Show()
        {
            _hasBeenToggledExternally = true;
            GameObject target = hudRoot != null ? hudRoot : gameObject;
            target.SetActive(true);
        }

        public void Hide()
        {
            _hasBeenToggledExternally = true;
            StopActiveRoutines();
            GameObject target = hudRoot != null ? hudRoot : gameObject;
            target.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (visible)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        public void SetCrosshairVisible(bool visible)
        {
            if (crosshairRoot != null)
            {
                crosshairRoot.SetActive(visible);
            }
        }

        public void BindPlayerDash(PlayerDash dash)
        {
            if (playerDash != null)
            {
                playerDash.OnDashCooldownChanged -= SetDashCooldown;
            }

            playerDash = dash;

            if (isActiveAndEnabled && playerDash != null)
            {
                playerDash.OnDashCooldownChanged += SetDashCooldown;
                SetDashCooldown(playerDash.DashCooldownRemaining, 1.5f);
            }
        }

        public void BindDuelCountdown(PvPDuelCountdown countdown)
        {
            if (duelCountdown != null)
            {
                duelCountdown.OnCountdownTick -= ShowCountdownTick;
            }

            duelCountdown = countdown;

            if (isActiveAndEnabled && duelCountdown != null)
            {
                duelCountdown.OnCountdownTick += ShowCountdownTick;
                if (duelCountdown.SecondsRemaining.Value >= 0)
                {
                    ShowCountdownTick(duelCountdown.SecondsRemaining.Value);
                }
            }
        }

        public void BindHealths(NetworkPlayerHealth localHealth, NetworkPlayerHealth remoteHealth)
        {
            if (myHealth != null)
            {
                myHealth.OnSyncedHealthChanged -= SetMyHp;
            }

            if (opponentHealth != null)
            {
                opponentHealth.OnSyncedHealthChanged -= SetOpponentHp;
            }

            myHealth = localHealth;
            opponentHealth = remoteHealth;

            if (isActiveAndEnabled)
            {
                if (myHealth != null)
                {
                    myHealth.OnSyncedHealthChanged += SetMyHp;
                    SetMyHp(myHealth.CurrentHp, myHealth.MaxHp);
                }

                if (opponentHealth != null)
                {
                    opponentHealth.OnSyncedHealthChanged += SetOpponentHp;
                    SetOpponentHp(opponentHealth.CurrentHp, opponentHealth.MaxHp);
                }
            }
        }

        /// <summary>
        /// Updates MY HP bar fill (green) and label.
        /// </summary>
        public void SetMyHp(float current, float max)
        {
            float safeMax = Mathf.Max(1f, max);
            float safeCurrent = Mathf.Clamp(current, 0f, safeMax);
            float ratio = safeCurrent / safeMax;
            MyHpRatio = ratio;

            ApplyBarFill(myHpFillImage, ratio);

            if (myHpText != null)
            {
                myHpText.text = $"MY HP {Mathf.CeilToInt(safeCurrent)} / {Mathf.CeilToInt(safeMax)}";
            }
        }

        /// <summary>
        /// Updates OPPONENT HP bar fill (exact percentage width) and label.
        /// Example: SetOpponentHp(60, 125) fills 48% width.
        /// </summary>
        public void SetOpponentHp(float current, float max)
        {
            float safeMax = Mathf.Max(1f, max);
            float safeCurrent = Mathf.Clamp(current, 0f, safeMax);
            float ratio = safeCurrent / safeMax;
            OpponentHpRatio = ratio;

            ApplyBarFill(opponentHpFillImage, ratio);

            if (opponentHpText != null)
            {
                opponentHpText.text = $"OPPONENT {Mathf.CeilToInt(safeCurrent)} / {Mathf.CeilToInt(safeMax)}";
            }
        }

        /// <summary>
        /// Sets the opponent's identity color badge (e.g., Blue #00B4FF or Green #44FF1A).
        /// </summary>
        public void SetOpponentIdentityColor(Color color)
        {
            if (opponentColorBadge != null)
            {
                opponentColorBadge.color = color;
            }
        }

        /// <summary>
        /// Updates DASH cooldown bar and label (compatible with PlayerDash.OnDashCooldownChanged).
        /// </summary>
        public void SetDashCooldown(float remaining, float totalCooldown)
        {
            float safeTotal = Mathf.Max(0.01f, totalCooldown);
            float safeRemaining = Mathf.Clamp(remaining, 0f, safeTotal);
            bool ready = safeRemaining <= 0.001f;
            float ratio = ready ? 1f : Mathf.Clamp01(1f - (safeRemaining / safeTotal));
            DashFillRatio = ratio;

            ApplyBarFill(dashFillImage, ratio);

            if (dashFillImage != null)
            {
                dashFillImage.color = ready ? dashReadyColor : dashCooldownColor;
            }

            if (dashText != null)
            {
                dashText.text = ready ? "DASH READY" : $"DASH {safeRemaining:0.0}s";
                dashText.color = ready ? Color.white : dashCooldownColor;
            }
        }

        /// <summary>
        /// Displays 3, 2, 1, or FIGHT! (when tick == 0), matching PvPDuelCountdown.OnCountdownTick.
        /// </summary>
        public void ShowCountdownTick(int secondsRemaining)
        {
            if (countdownText == null)
            {
                return;
            }

            if (_hideFightRoutine != null)
            {
                StopCoroutine(_hideFightRoutine);
                _hideFightRoutine = null;
            }

            if (secondsRemaining < 0)
            {
                HideCountdown();
                return;
            }

            countdownText.gameObject.SetActive(true);
            if (secondsRemaining == 0)
            {
                countdownText.text = "FIGHT!";
                countdownText.color = fightTextColor;
                UiSfxPlayer.Instance?.PlayFightHorn();
                UiTweenJuice.PlayPulse(this, ref _countdownPulseRoutine, countdownText.transform, 1.48f, 0.3f);
                if (gameObject.activeInHierarchy)
                {
                    _hideFightRoutine = StartCoroutine(HideCountdownAfterDelay());
                }
            }
            else
            {
                countdownText.text = secondsRemaining.ToString();
                countdownText.color = countdownNumberColor;
                UiSfxPlayer.Instance?.PlayCountdownTick();
                UiTweenJuice.PlayPulse(this, ref _countdownPulseRoutine, countdownText.transform, 1.32f, 0.24f);
            }
        }

        public void HideCountdown()
        {
            if (_hideFightRoutine != null)
            {
                StopCoroutine(_hideFightRoutine);
                _hideFightRoutine = null;
            }

            UiTweenJuice.StopTracked(this, ref _countdownPulseRoutine);

            if (countdownText != null)
            {
                countdownText.transform.localScale = Vector3.one;
                countdownText.text = string.Empty;
                countdownText.gameObject.SetActive(false);
            }
        }

        private IEnumerator HideCountdownAfterDelay()
        {
            yield return new WaitForSeconds(fightDisplayDuration);
            _hideFightRoutine = null;
            HideCountdown();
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

            RectTransform rect = fillImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(clamped, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void SubscribeBindings()
        {
            if (playerDash != null)
            {
                playerDash.OnDashCooldownChanged += SetDashCooldown;
            }

            if (duelCountdown != null)
            {
                duelCountdown.OnCountdownTick += ShowCountdownTick;
            }

            if (myHealth != null)
            {
                myHealth.OnSyncedHealthChanged += SetMyHp;
            }

            if (opponentHealth != null)
            {
                opponentHealth.OnSyncedHealthChanged += SetOpponentHp;
            }
        }

        private void UnsubscribeBindings()
        {
            if (playerDash != null)
            {
                playerDash.OnDashCooldownChanged -= SetDashCooldown;
            }

            if (duelCountdown != null)
            {
                duelCountdown.OnCountdownTick -= ShowCountdownTick;
            }

            if (myHealth != null)
            {
                myHealth.OnSyncedHealthChanged -= SetMyHp;
            }

            if (opponentHealth != null)
            {
                opponentHealth.OnSyncedHealthChanged -= SetOpponentHp;
            }
        }

        private void StopActiveRoutines()
        {
            if (_hideFightRoutine != null)
            {
                StopCoroutine(_hideFightRoutine);
                _hideFightRoutine = null;
            }

            UiTweenJuice.StopTracked(this, ref _countdownPulseRoutine);
            if (countdownText != null)
            {
                countdownText.transform.localScale = Vector3.one;
            }

            if (_debugSimulateRoutine != null)
            {
                StopCoroutine(_debugSimulateRoutine);
                _debugSimulateRoutine = null;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/AC: SetOpponentHp(60, 125) -> 48%")]
        private void DebugTestOpponentHp48Percent()
        {
            Show();
            SetOpponentHp(60f, 125f);
            Debug.Log($"[DuelHudUI] SetOpponentHp(60, 125) -> OpponentHpRatio={OpponentHpRatio:0.00} ({OpponentHpRatio * 100f:0.0}%)", this);
        }

        [ContextMenu("Test/Simulate Countdown 3-2-1-FIGHT!")]
        private void DebugSimulateCountdown()
        {
            Show();
            if (_debugSimulateRoutine != null)
            {
                StopCoroutine(_debugSimulateRoutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _debugSimulateRoutine = StartCoroutine(SimulateCountdownAndDashRoutine());
            }
        }

        [ContextMenu("Test/Simulate Dash Cooldown (1.5s)")]
        private void DebugSimulateDashCooldown()
        {
            Show();
            if (_debugSimulateRoutine != null)
            {
                StopCoroutine(_debugSimulateRoutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _debugSimulateRoutine = StartCoroutine(SimulateDashRoutine());
            }
        }

        [ContextMenu("Test/Show Duel HUD")]
        private void DebugShowHud()
        {
            Show();
            SetMyHp(previewMyHp, previewMyMaxHp);
            SetOpponentHp(previewOpponentHp, previewOpponentMaxHp);
            SetDashCooldown(0f, 1.5f);
        }

        [ContextMenu("Test/Hide Duel HUD")]
        private void DebugHideHud()
        {
            Hide();
        }

        private IEnumerator SimulateCountdownAndDashRoutine()
        {
            for (int tick = 3; tick >= 1; tick--)
            {
                ShowCountdownTick(tick);
                yield return new WaitForSeconds(0.8f);
            }

            ShowCountdownTick(0);
            _debugSimulateRoutine = null;
        }

        private IEnumerator SimulateDashRoutine()
        {
            const float total = 1.5f;
            float remaining = total;
            while (remaining > 0f)
            {
                SetDashCooldown(remaining, total);
                yield return null;
                remaining -= Time.deltaTime;
            }

            SetDashCooldown(0f, total);
            _debugSimulateRoutine = null;
        }
#endif
    }
}
