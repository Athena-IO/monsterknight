using System.Collections;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Match;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// End-to-end sandbox driver for UI_Sandbox.unity (KM-P3-T16).
    /// Walks interactively through MainMenu -> Lobby -> WaveHUD -> Shop -> Waiting -> DuelHUD -> WinnerScreen -> Rematch
    /// using the real Phase 3 UI prefabs and ShopTransactionController without NGO dependencies.
    /// </summary>
    public class Phase3UiFlowTester : MonoBehaviour
    {
        [Header("Phase 3 UI Prefabs")]
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private LobbyRoomUI lobbyRoomUI;
        [SerializeField] private WaveHudUI waveHudUI;
        [SerializeField] private ShopPanelUI shopPanelUI;
        [SerializeField] private WaitingForOpponentUI waitingForOpponentUI;
        [SerializeField] private PauseMenuUI pauseMenuUI;
        [SerializeField] private DuelHudUI duelHudUI;
        [SerializeField] private WinnerScreenUI winnerScreenUI;

        [Header("Audio (Optional)")]
        [SerializeField] private MusicManager musicManager;

        [Header("Economy & Player Sandbox")]
        [SerializeField] private ShopTransactionController shopController;
        [SerializeField] private CurrencyWallet currencyWallet;
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private HealthComponent playerHealth;

        [Header("Flow Timing (Seconds)")]
        [SerializeField] private bool runOnStart = true;
        [SerializeField, Min(0)] private int simulatedWave3Cans = 20;
        [SerializeField, Min(0.1f)] private float lobbyJoinDelay = 1.0f;
        [SerializeField, Min(0.1f)] private float waveHudPreviewDelay = 1.0f;
        [SerializeField, Min(0.1f)] private float waitingReadyDelay = 1.2f;
        [SerializeField, Min(0.1f)] private float duelStartDelay = 0.7f;
        [SerializeField, Min(0.2f)] private float countdownStepDelay = 0.75f;
        [SerializeField, Min(0.2f)] private float duelExchangeDelay = 1.2f;
        [SerializeField, Min(0.1f)] private float rematchResetDelay = 1.0f;

        private Coroutine _activeRoutine;
        private bool _subscribed;

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            if (runOnStart)
            {
                BeginAtMainMenu();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            StopActiveRoutine();
        }

        [ContextMenu("Test/Restart Full Flow (From MainMenu)")]
        public void BeginAtMainMenu()
        {
            StopActiveRoutine();
            ResetSandboxMatchState();
            HideAllPhasePanels();

            if (mainMenuUI != null)
            {
                mainMenuUI.Show();
            }

            ApplyMusicPhase(MatchPhase.Lobby);
            Debug.Log("[Phase3UiFlowTester] Flow started at MainMenu. Click HOST MATCH (or enter code + JOIN MATCH).", this);
        }

        private void HideAllPhasePanels()
        {
            if (mainMenuUI != null) mainMenuUI.Hide();
            if (lobbyRoomUI != null) lobbyRoomUI.Hide();
            if (waveHudUI != null) waveHudUI.SetVisible(false);
            if (shopPanelUI != null) shopPanelUI.HideShop();
            if (waitingForOpponentUI != null) waitingForOpponentUI.Hide();
            if (pauseMenuUI != null) pauseMenuUI.Hide();
            if (duelHudUI != null) duelHudUI.Hide();
            if (winnerScreenUI != null) winnerScreenUI.Hide();
        }

        private void ResetSandboxMatchState()
        {
            if (runtimeStats != null)
            {
                runtimeStats.ResetToBase();
            }

            if (playerHealth != null)
            {
                float baseHp = runtimeStats != null ? runtimeStats.MaxHp : 100f;
                playerHealth.Initialize(baseHp);
                playerHealth.ResetHealth();
            }

            if (currencyWallet != null)
            {
                currencyWallet.ResetWallet();
            }

            if (shopController != null)
            {
                shopController.ResetShopStock();
            }
        }

        private void HandleHostRequested()
        {
            EnterLobby(isHost: true);
        }

        private void HandleJoinRequested(string joinCode)
        {
            EnterLobby(isHost: false, joinCode);
        }

        private void EnterLobby(bool isHost, string code = "MK7X92")
        {
            StopActiveRoutine();
            if (mainMenuUI != null) mainMenuUI.Hide();
            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.Show(code, isHost, 1);
            }

            ApplyMusicPhase(MatchPhase.Lobby);
            Debug.Log($"[Phase3UiFlowTester] Entered Lobby (isHost={isHost}). Simulating Player 2 join...", this);
            _activeRoutine = StartCoroutine(SimulateSecondPlayerJoinRoutine(isHost));
        }

        private IEnumerator SimulateSecondPlayerJoinRoutine(bool isHost)
        {
            yield return new WaitForSeconds(lobbyJoinDelay);

            if (lobbyRoomUI != null && lobbyRoomUI.IsVisible)
            {
                lobbyRoomUI.UpdatePlayers(2, isHost);
                if (isHost)
                {
                    Debug.Log("[Phase3UiFlowTester] Player 2 connected! Click START MATCH.", this);
                }
                else
                {
                    yield return new WaitForSeconds(1.0f);
                    HandleStartMatchRequested();
                }
            }

            _activeRoutine = null;
        }

        private void HandleStartMatchRequested()
        {
            StopActiveRoutine();
            if (lobbyRoomUI != null) lobbyRoomUI.Hide();

            if (currencyWallet != null)
            {
                currencyWallet.ResetWallet();
                currencyWallet.Add(simulatedWave3Cans);
            }

            if (waveHudUI != null)
            {
                waveHudUI.ApplyMatchPhase(MatchPhase.Waves);
                waveHudUI.SetWave(3, 3);
                waveHudUI.SetOpponentStatusText("In Shop");
                if (playerHealth != null)
                {
                    waveHudUI.SetHp(playerHealth.CurrentHp, playerHealth.MaxHp);
                }

                if (currencyWallet != null)
                {
                    waveHudUI.SetCans(currencyWallet.ClassicCans);
                }
            }

            Debug.Log($"[Phase3UiFlowTester] WaveHUD active ({simulatedWave3Cans} Cans). Opening Pre-Duel Shop...", this);
            ApplyMusicPhase(MatchPhase.Waves);
            _activeRoutine = StartCoroutine(OpenShopAfterWavePreviewRoutine());
        }

        private IEnumerator OpenShopAfterWavePreviewRoutine()
        {
            yield return new WaitForSeconds(waveHudPreviewDelay);

            if (shopController != null)
            {
                shopController.OpenShop();
            }
            else if (shopPanelUI != null)
            {
                int cans = currencyWallet != null ? currencyWallet.ClassicCans : simulatedWave3Cans;
                shopPanelUI.ShowShop(cans);
            }

            ApplyMusicPhase(MatchPhase.Shop);
            Debug.Log("[Phase3UiFlowTester] Shop open! Buy upgrades (e.g. Red/Gold) then click READY FOR DUEL.", this);
            _activeRoutine = null;
        }

        private void HandleShopReadyClicked()
        {
            StopActiveRoutine();
            if (shopPanelUI != null) shopPanelUI.HideShop();

            if (waveHudUI != null)
            {
                waveHudUI.ApplyMatchPhase(MatchPhase.WaitingForOpponent);
                waveHudUI.SetOpponentStatusText("In Shop");
            }

            if (waitingForOpponentUI != null)
            {
                waitingForOpponentUI.Show("Opponent: In Shop");
            }

            ApplyMusicPhase(MatchPhase.WaitingForOpponent);
            Debug.Log("[Phase3UiFlowTester] WaitingForOpponent open. Simulating opponent finishing shop...", this);
            _activeRoutine = StartCoroutine(WaitingThenDuelRoutine());
        }

        private IEnumerator WaitingThenDuelRoutine()
        {
            yield return new WaitForSeconds(waitingReadyDelay);

            if (waitingForOpponentUI != null)
            {
                waitingForOpponentUI.SetOpponentReady();
            }

            if (waveHudUI != null)
            {
                waveHudUI.SetOpponentStatusText("Ready!");
            }

            yield return new WaitForSeconds(duelStartDelay);

            if (waitingForOpponentUI != null)
            {
                waitingForOpponentUI.Hide();
            }

            if (waveHudUI != null)
            {
                waveHudUI.ApplyMatchPhase(MatchPhase.DuelCountdown);
            }
            else if (duelHudUI != null)
            {
                duelHudUI.Show();
            }

            ApplyMusicPhase(MatchPhase.DuelCountdown);

            float myMax = playerHealth != null ? playerHealth.MaxHp : 100f;
            float myHp = playerHealth != null ? playerHealth.CurrentHp : 100f;
            if (duelHudUI != null)
            {
                duelHudUI.SetMyHp(myHp, myMax);
                duelHudUI.SetOpponentHp(125f, 125f);
                duelHudUI.SetDashCooldown(0f, 1.5f);
            }

            Debug.Log("[Phase3UiFlowTester] DuelHUD active! Running 3-2-1-FIGHT! countdown...", this);
            for (int tick = 3; tick >= 1; tick--)
            {
                if (duelHudUI != null)
                {
                    duelHudUI.ShowCountdownTick(tick);
                }

                yield return new WaitForSeconds(countdownStepDelay);
            }

            if (duelHudUI != null)
            {
                duelHudUI.ShowCountdownTick(0);
                duelHudUI.SetDashCooldown(0.9f, 1.5f);
            }

            ApplyMusicPhase(MatchPhase.PvP);

            yield return new WaitForSeconds(duelExchangeDelay * 0.5f);

            if (duelHudUI != null)
            {
                duelHudUI.SetOpponentHp(60f, 125f);
                duelHudUI.SetMyHp(Mathf.Max(20f, myHp - 25f), myMax);
                duelHudUI.SetDashCooldown(0f, 1.5f);
            }

            yield return new WaitForSeconds(duelExchangeDelay * 0.5f);

            if (duelHudUI != null)
            {
                duelHudUI.SetOpponentHp(0f, 125f);
                duelHudUI.Hide();
            }

            if (waveHudUI != null)
            {
                waveHudUI.ApplyMatchPhase(MatchPhase.MatchOver);
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.ShowResult(WinnerScreenUI.ResultType.Victory);
            }

            ApplyMusicPhase(MatchPhase.MatchOver);
            Debug.Log("[Phase3UiFlowTester] Duel ended -> VICTORY screen open! Click REMATCH or MAIN MENU.", this);
            _activeRoutine = null;
        }

        private void HandleRematchClicked()
        {
            StopActiveRoutine();
            Debug.Log("[Phase3UiFlowTester] Rematch requested -> Waiting for second vote...", this);
            _activeRoutine = StartCoroutine(SimulateRematchRoutine());
        }

        private IEnumerator SimulateRematchRoutine()
        {
            yield return new WaitForSeconds(rematchResetDelay);

            if (winnerScreenUI != null)
            {
                winnerScreenUI.SetRematchVoteState(2, 2);
            }

            yield return new WaitForSeconds(0.5f);

            ResetSandboxMatchState();
            HideAllPhasePanels();

            if (waveHudUI != null)
            {
                waveHudUI.ApplyMatchPhase(MatchPhase.Waves);
                waveHudUI.SetWave(1, 3);
                waveHudUI.SetOpponentWave(1, 3);
                if (playerHealth != null) waveHudUI.SetHp(playerHealth.CurrentHp, playerHealth.MaxHp);
                if (currencyWallet != null) waveHudUI.SetCans(currencyWallet.ClassicCans);
            }

            ApplyMusicPhase(MatchPhase.Waves);
            Debug.Log("[Phase3UiFlowTester] Rematch reset complete! Returned cleanly to WaveHUD (Wave 1/3, 100 HP, 0 Cans).", this);
            _activeRoutine = null;
        }

        private void HandleReturnToMainMenu()
        {
            BeginAtMainMenu();
        }

        private void SubscribeEvents()
        {
            if (_subscribed)
            {
                return;
            }

            if (mainMenuUI != null)
            {
                mainMenuUI.OnHostRequested += HandleHostRequested;
                mainMenuUI.OnJoinRequested += HandleJoinRequested;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked += HandleStartMatchRequested;
                lobbyRoomUI.OnLeaveClicked += HandleReturnToMainMenu;
            }

            if (shopPanelUI != null)
            {
                shopPanelUI.OnReadyClicked += HandleShopReadyClicked;
            }

            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnLeaveMatchRequested += HandleReturnToMainMenu;
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.OnRematchClicked += HandleRematchClicked;
                winnerScreenUI.OnMainMenuClicked += HandleReturnToMainMenu;
            }

            _subscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed)
            {
                return;
            }

            if (mainMenuUI != null)
            {
                mainMenuUI.OnHostRequested -= HandleHostRequested;
                mainMenuUI.OnJoinRequested -= HandleJoinRequested;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked -= HandleStartMatchRequested;
                lobbyRoomUI.OnLeaveClicked -= HandleReturnToMainMenu;
            }

            if (shopPanelUI != null)
            {
                shopPanelUI.OnReadyClicked -= HandleShopReadyClicked;
            }

            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnLeaveMatchRequested -= HandleReturnToMainMenu;
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.OnRematchClicked -= HandleRematchClicked;
                winnerScreenUI.OnMainMenuClicked -= HandleReturnToMainMenu;
            }

            _subscribed = false;
        }

        private void StopActiveRoutine()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
        }

        private void ApplyMusicPhase(MatchPhase phase)
        {
            MusicManager manager = musicManager != null ? musicManager : MusicManager.Instance;
            if (manager != null)
            {
                manager.ApplyMatchPhase(phase);
            }
        }
    }
}
