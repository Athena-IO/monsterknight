using System;
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using MonsterKnight.Match;
using MonsterKnight.Player;
using MonsterKnight.UI;
using UnityEngine;

namespace MonsterKnight.Upgrades
{
    /// <summary>
    /// Orchestrates the single-player arena loop:
    /// Wave 1 -> Draft 1 -> Wave 2 -> Draft 2 -> Wave 3 -> Draft 3 -> OnAllWavesCompleted.
    /// Emits OnDraftOpened / OnDraftClosed so PlayerUiFocusBridge can lock/unlock the cursor.
    /// </summary>
    public class WaveDraftFlowController : MonoBehaviour
    {
        public enum FlowState
        {
            Idle,
            WaveActive,
            DraftSelection,
            Completed
        }

        [Header("Scene References")]
        [SerializeField] private WaveSpawner waveSpawner;
        [SerializeField] private DraftPanelUI draftPanelUI;

        [Header("Optional Reward Receivers")]
        [SerializeField] private PlayerUpgradeReceiver upgradeReceiver;
        [SerializeField] private CurrencyWallet currencyWallet;

        [Header("Audio (Optional)")]
        [SerializeField] private MusicManager musicManager;

        [Header("Startup")]
        [Tooltip("Automatically calls StartFlow on Start. Disable when driven externally (e.g., NetworkMatchManager).")]
        [SerializeField] private bool autoStartFlow = false;

        public FlowState State { get; private set; } = FlowState.Idle;
        public int LastClearedWave => _lastClearedWave;

        public event Action OnDraftOpened;
        public event Action OnDraftClosed;
        public event Action<UpgradeCardData> OnCardApplied;
        public event Action OnAllWavesCompleted;

        private int _lastClearedWave;
        private bool _isSubscribed;

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            if (autoStartFlow)
            {
                StartFlow();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        /// <summary>
        /// Binds runtime references (useful when spawned player components register dynamically).
        /// </summary>
        public void BindReferences(
            WaveSpawner spawner,
            DraftPanelUI draftUI,
            PlayerUpgradeReceiver receiver = null,
            CurrencyWallet wallet = null)
        {
            UnsubscribeEvents();

            waveSpawner = spawner;
            draftPanelUI = draftUI;
            upgradeReceiver = receiver;
            currencyWallet = wallet;

            if (isActiveAndEnabled)
            {
                SubscribeEvents();
            }
        }

        /// <summary>
        /// Resets any prior state and starts the sequence from Wave 1.
        /// </summary>
        public void StartFlow()
        {
            if (waveSpawner == null || draftPanelUI == null)
            {
                Debug.LogWarning("[WaveDraftFlowController] Cannot StartFlow: WaveSpawner or DraftPanelUI is missing.", this);
                return;
            }

            ResetFlow();
            SubscribeEvents();

            waveSpawner.SetAutoAdvance(false);
            draftPanelUI.HideDraft();

            State = FlowState.WaveActive;
            ApplyMusicPhase(MatchPhase.Waves);
            Debug.Log("[WaveDraftFlowController] Flow started -> Wave 1.", this);
            waveSpawner.StartWaveSequence();
        }

        /// <summary>
        /// Clears all intermediate flow state, hides Draft UI, and resets the spawner for a clean restart.
        /// </summary>
        public void ResetFlow()
        {
            bool wasDraftOpen = State == FlowState.DraftSelection;
            State = FlowState.Idle;
            _lastClearedWave = 0;

            if (draftPanelUI != null)
            {
                draftPanelUI.HideDraft();
            }

            if (waveSpawner != null)
            {
                waveSpawner.ResetSequence();
            }

            if (wasDraftOpen)
            {
                OnDraftClosed?.Invoke();
            }
        }

        private void SubscribeEvents()
        {
            if (_isSubscribed)
            {
                return;
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnWaveCleared += HandleWaveCleared;
            }

            if (draftPanelUI != null)
            {
                draftPanelUI.OnCardSelected += HandleCardSelected;
            }

            _isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_isSubscribed)
            {
                return;
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnWaveCleared -= HandleWaveCleared;
            }

            if (draftPanelUI != null)
            {
                draftPanelUI.OnCardSelected -= HandleCardSelected;
            }

            _isSubscribed = false;
        }

        private void HandleWaveCleared(int waveNumber)
        {
            if (State != FlowState.WaveActive || draftPanelUI == null)
            {
                return;
            }

            _lastClearedWave = waveNumber;
            State = FlowState.DraftSelection;

            Debug.Log($"[WaveDraftFlowController] Wave {waveNumber} cleared -> Opening Draft {waveNumber}.", this);
            ApplyMusicPhase(MatchPhase.Shop);
            draftPanelUI.ShowDraft();
            OnDraftOpened?.Invoke();
        }

        private void HandleCardSelected(UpgradeCardData chosenCard)
        {
            if (State != FlowState.DraftSelection || chosenCard == null)
            {
                return;
            }

            ApplyChosenCard(chosenCard);
            OnDraftClosed?.Invoke();

            int totalWaves = waveSpawner != null ? waveSpawner.TotalWaves : 0;
            if (_lastClearedWave < totalWaves && waveSpawner != null)
            {
                State = FlowState.WaveActive;
                ApplyMusicPhase(MatchPhase.Waves);
                Debug.Log($"[WaveDraftFlowController] Draft {_lastClearedWave} complete -> Starting Wave {_lastClearedWave + 1}.", this);
                waveSpawner.StartNextWave();
            }
            else
            {
                State = FlowState.Completed;
                ApplyMusicPhase(MatchPhase.Shop);
                Debug.Log("[WaveDraftFlowController] OnAllWavesCompleted!", this);
                OnAllWavesCompleted?.Invoke();
            }
        }

        private void ApplyChosenCard(UpgradeCardData card)
        {
            if (card.isReservedPlaceholder && currencyWallet != null)
            {
                int bonusCans = Mathf.Max(1, Mathf.RoundToInt(card.upgradeAmount));
                currencyWallet.Add(bonusCans);
            }

            if (upgradeReceiver != null)
            {
                upgradeReceiver.ApplyUpgrade(card);
            }

            OnCardApplied?.Invoke(card);
        }

        private void ApplyMusicPhase(MatchPhase phase)
        {
            MusicManager manager = musicManager != null ? musicManager : MusicManager.Instance;
            if (manager != null)
            {
                manager.ApplyMatchPhase(phase);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Start Wave-Draft Flow")]
        private void DebugStartFlow()
        {
            StartFlow();
        }

        [ContextMenu("Test/Reset Flow")]
        private void DebugResetFlow()
        {
            ResetFlow();
        }
#endif
    }
}
