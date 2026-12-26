using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using MonsterKnight.Upgrades;
using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Connects runtime health, currency, and wave progression components to <see cref="WaveHudUI"/>
    /// without coupling WaveHudUI directly to gameplay or networking dependencies.
    /// </summary>
    public class WaveHudBinder : MonoBehaviour
    {
        [Header("Target HUD")]
        [SerializeField] private WaveHudUI hud;

        [Header("Gameplay Sources")]
        [SerializeField] private HealthComponent playerHealth;
        [SerializeField] private CurrencyWallet currencyWallet;
        [SerializeField] private WaveSpawner waveSpawner;
        [SerializeField] private WaveDraftFlowController flowController;

        private int _lastWave = -1;
        private int _lastTotalWaves = -1;
        private bool _subscribed;

        private void OnEnable()
        {
            SubscribeSources();
        }

        private void Start()
        {
            SyncAll();
        }

        private void Update()
        {
            SyncWaveIfChanged();
        }

        private void OnDisable()
        {
            UnsubscribeSources();
        }

        /// <summary>
        /// Dynamically binds gameplay sources to the HUD (e.g. when a networked local player spawns).
        /// </summary>
        public void Bind(
            WaveHudUI targetHud,
            HealthComponent health,
            CurrencyWallet wallet,
            WaveSpawner spawner,
            WaveDraftFlowController flow = null)
        {
            UnsubscribeSources();

            hud = targetHud;
            playerHealth = health;
            currencyWallet = wallet;
            waveSpawner = spawner;
            flowController = flow;

            _lastWave = -1;
            _lastTotalWaves = -1;

            if (isActiveAndEnabled)
            {
                SubscribeSources();
            }

            SyncAll();
        }

        /// <summary>
        /// Pushes current HP, cans, and wave counts immediately to the HUD.
        /// </summary>
        public void SyncAll()
        {
            if (hud == null)
            {
                return;
            }

            if (playerHealth != null)
            {
                hud.SetHp(playerHealth.CurrentHp, playerHealth.MaxHp);
            }

            if (currencyWallet != null)
            {
                hud.SetCans(currencyWallet.ClassicCans);
            }

            SyncWaveIfChanged(force: true);
        }

        private void SubscribeSources()
        {
            if (_subscribed)
            {
                return;
            }

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += HandleHealthChanged;
            }

            if (currencyWallet != null)
            {
                currencyWallet.OnChanged += HandleCansChanged;
            }

            if (flowController != null)
            {
                flowController.OnAllWavesCompleted += HandleAllWavesCompleted;
            }

            _subscribed = true;
        }

        private void UnsubscribeSources()
        {
            if (!_subscribed)
            {
                return;
            }

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }

            if (currencyWallet != null)
            {
                currencyWallet.OnChanged -= HandleCansChanged;
            }

            if (flowController != null)
            {
                flowController.OnAllWavesCompleted -= HandleAllWavesCompleted;
            }

            _subscribed = false;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (hud != null)
            {
                hud.SetHp(current, max);
            }
        }

        private void HandleCansChanged(int totalCans)
        {
            if (hud != null)
            {
                hud.SetCans(totalCans);
            }
        }

        private void HandleAllWavesCompleted()
        {
            SyncAll();
            int finalCans = currencyWallet != null ? currencyWallet.ClassicCans : 0;
            int waveCur = waveSpawner != null ? waveSpawner.CurrentWaveNumber : 0;
            int waveTotal = waveSpawner != null ? waveSpawner.TotalWaves : 0;
            Debug.Log($"[WaveHudBinder] Track B E2E Complete | Wave {waveCur}/{waveTotal} | Final Cans = {finalCans}", this);
        }

        private void SyncWaveIfChanged(bool force = false)
        {
            if (hud == null || waveSpawner == null)
            {
                return;
            }

            int current = waveSpawner.CurrentWaveNumber;
            int total = waveSpawner.TotalWaves;
            if (!force && current == _lastWave && total == _lastTotalWaves)
            {
                return;
            }

            _lastWave = current;
            _lastTotalWaves = total;
            hud.SetWave(current, total);
        }
    }
}
