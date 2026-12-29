using MonsterKnight.Network;
using MonsterKnight.Player;
using MonsterKnight.UI;
using MonsterKnight.Upgrades;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Single lightweight integration bridge for Main_Game.unity (SYNC-P4/P5).
    /// Connects Track A (Relay, NGO MatchManager, PvPDuelCountdown, BestOfThree, SafeShopHub, Rematch)
    /// to Track B's 12 polished UI/Audio prefabs without modifying Kamran's scripts!
    /// </summary>
    public class MainGameMatchFlowBridge : MonoBehaviour
    {
        [Header("Track A — Network & Match Core")]
        [SerializeField] private RelayHostJoin relayHostJoin;
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private PvPDuelCountdown duelCountdown;
        [SerializeField] private NetworkDuelEndHandler duelEndHandler;
        [SerializeField] private NetworkRematchController rematchController;
        [SerializeField] private PreDuelSafeHubController safeHubController;
        [SerializeField] private BestOfThreeMatchTracker bestOfThree;

        [Header("Track B — UI & Audio Prefabs")]
        [SerializeField] private MainMenuUI mainMenuUI;
        [SerializeField] private LobbyRoomUI lobbyRoomUI;
        [SerializeField] private WaveHudUI waveHudUI;
        [SerializeField] private DuelHudUI duelHudUI;
        [SerializeField] private WinnerScreenUI winnerScreenUI;
        [SerializeField] private PauseMenuUI pauseMenuUI;
        [SerializeField] private MusicManager musicManager;
        [SerializeField] private WaveDraftFlowController waveDraftFlow;

        private bool _duelHudBound;
        private bool _isLeaving;

        private void Awake()
        {
            AutoFindReferences();
        }

        private void Start()
        {
            AutoFindReferences();
            WireMenusAndAudio();
            ApplyInitialMenuState();
        }

        private void OnEnable()
        {
            AutoFindReferences();
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (NetworkManager.Singleton == null) return;

            if (lobbyRoomUI != null && lobbyRoomUI.IsVisible)
            {
                bool isHost = NetworkManager.Singleton.IsServer;
                int count = NetworkManager.Singleton.ConnectedClientsList.Count;
                lobbyRoomUI.UpdatePlayers(count, isHost);
            }

            if (matchManager != null && matchManager.IsSpawned &&
                (matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown || matchManager.CurrentPhase.Value == MatchPhase.PvP))
            {
                if (!_duelHudBound)
                {
                    TryBindDuelHudHealths();
                }
            }
        }

        private void WireMenusAndAudio()
        {
            if (mainMenuUI != null && relayHostJoin != null)
            {
                mainMenuUI.BindRelay(relayHostJoin);
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.BindNetworkControllers(duelEndHandler, rematchController);
            }

            if (musicManager != null && matchManager != null)
            {
                musicManager.BindNetworkMatchManager(matchManager);
            }

            if (waveHudUI != null)
            {
                waveHudUI.BindPhaseSwitching(duelHudUI, matchManager);
            }

            if (duelHudUI != null && duelCountdown != null)
            {
                duelHudUI.BindDuelCountdown(duelCountdown);
            }
        }

        private void ApplyInitialMenuState()
        {
            mainMenuUI?.Show();
            lobbyRoomUI?.Hide();
            waveHudUI?.Hide();
            duelHudUI?.Hide();
            winnerScreenUI?.Hide();
            SetLocalCursorActive(false);
        }

        private void HandleSessionConnected(string joinCode)
        {
            mainMenuUI?.Hide();
            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            int count = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsList.Count : 1;
            lobbyRoomUI?.Show(joinCode, isHost, count);
            SetLocalCursorActive(false);
        }

        private void HandleStartMatchClicked()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            {
                return;
            }

            if (matchManager != null && matchManager.IsSpawned)
            {
                matchManager.StartWavesPhase();
            }
        }

        private async void HandleLeaveClicked()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            try
            {
                if (relayHostJoin != null)
                {
                    await relayHostJoin.LeaveSessionAsync();
                }

                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }

                ApplyInitialMenuState();
            }
            finally
            {
                _isLeaving = false;
            }
        }

        private void HandleMatchPhaseChanged(MatchPhase phase)
        {
            musicManager?.ApplyMatchPhase(phase);
            waveHudUI?.ApplyMatchPhase(phase);

            switch (phase)
            {
                case MatchPhase.Lobby:
                    _duelHudBound = false;
                    ApplyInitialMenuState();
                    break;

                case MatchPhase.Waves:
                    _duelHudBound = false;
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    duelHudUI?.Hide();
                    waveHudUI?.Show();
                    SetLocalCursorActive(true);
                    waveDraftFlow?.StartFlow();
                    break;

                case MatchPhase.Shop:
                case MatchPhase.WaitingForOpponent:
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    duelHudUI?.Hide();
                    SetLocalCursorActive(true);
                    break;

                case MatchPhase.DuelCountdown:
                case MatchPhase.PvP:
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    waveHudUI?.Hide();
                    duelHudUI?.Show();
                    TryBindDuelHudHealths();
                    SetLocalCursorActive(true);
                    break;

                case MatchPhase.MatchOver:
                    duelHudUI?.HideCountdown();
                    SetLocalCursorActive(false);
                    break;
            }
        }

        private void HandleAllWavesCompleted()
        {
            // When local player finishes 3 waves, enter Safe Shop Hub (60s timer + Merchant NPC)!
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && safeHubController != null && safeHubController.IsSpawned)
            {
                safeHubController.StartSafeShopHubServer();
            }
            else if (matchManager != null && matchManager.IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                matchManager.SetPhase(MatchPhase.Shop);
            }
        }

        private void HandleDraftOpened() => SetLocalCursorActive(false);
        private void HandleDraftClosed() => SetLocalCursorActive(true);

        private void HandleMainMenuFromWinner()
        {
            HandleLeaveClicked();
        }

        private void TryBindDuelHudHealths()
        {
            if (duelHudUI == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return;
            }

            NetworkPlayerHealth localHp = null;
            NetworkPlayerHealth opponentHp = null;
            PlayerDash localDash = null;

            foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                NetworkPlayerHealth hp = client.PlayerObject.GetComponent<NetworkPlayerHealth>();
                if (client.ClientId == NetworkManager.Singleton.LocalClientId)
                {
                    localHp = hp;
                    localDash = client.PlayerObject.GetComponent<PlayerDash>();
                }
                else
                {
                    opponentHp = hp;
                }
            }

            if (localHp != null)
            {
                duelHudUI.BindHealths(localHp, opponentHp);
                if (localDash != null) duelHudUI.BindPlayerDash(localDash);
                _duelHudBound = true;
            }
        }

        private static void SetLocalCursorActive(bool gameplayActive)
        {
            GameObject localObj = NetworkManager.Singleton?.LocalClient?.PlayerObject?.gameObject;
            if (localObj != null && localObj.TryGetComponent(out CursorController cursor))
            {
                cursor.SetGameplayInputActive(gameplayActive);
            }
            else
            {
                Cursor.lockState = gameplayActive ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !gameplayActive;
            }
        }

        private void Subscribe()
        {
            if (mainMenuUI != null)
            {
                mainMenuUI.OnSessionConnected += HandleSessionConnected;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked += HandleStartMatchClicked;
                lobbyRoomUI.OnLeaveClicked += HandleLeaveClicked;
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.OnMainMenuClicked += HandleMainMenuFromWinner;
            }

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandleMatchPhaseChanged;
            }

            if (waveDraftFlow != null)
            {
                waveDraftFlow.OnAllWavesCompleted += HandleAllWavesCompleted;
                waveDraftFlow.OnDraftOpened += HandleDraftOpened;
                waveDraftFlow.OnDraftClosed += HandleDraftClosed;
            }
        }

        private void Unsubscribe()
        {
            if (mainMenuUI != null)
            {
                mainMenuUI.OnSessionConnected -= HandleSessionConnected;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked -= HandleStartMatchClicked;
                lobbyRoomUI.OnLeaveClicked -= HandleLeaveClicked;
            }

            if (winnerScreenUI != null)
            {
                winnerScreenUI.OnMainMenuClicked -= HandleMainMenuFromWinner;
            }

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
            }

            if (waveDraftFlow != null)
            {
                waveDraftFlow.OnAllWavesCompleted -= HandleAllWavesCompleted;
                waveDraftFlow.OnDraftOpened -= HandleDraftOpened;
                waveDraftFlow.OnDraftClosed -= HandleDraftClosed;
            }
        }

        private void AutoFindReferences()
        {
            if (relayHostJoin == null) relayHostJoin = FindFirstObjectByType<RelayHostJoin>();
            if (matchManager == null) matchManager = FindFirstObjectByType<NetworkMatchManager>();
            if (duelCountdown == null) duelCountdown = FindFirstObjectByType<PvPDuelCountdown>();
            if (duelEndHandler == null) duelEndHandler = FindFirstObjectByType<NetworkDuelEndHandler>();
            if (rematchController == null) rematchController = FindFirstObjectByType<NetworkRematchController>();
            if (safeHubController == null) safeHubController = FindFirstObjectByType<PreDuelSafeHubController>();
            if (bestOfThree == null) bestOfThree = FindFirstObjectByType<BestOfThreeMatchTracker>();

            if (mainMenuUI == null) mainMenuUI = FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include);
            if (lobbyRoomUI == null) lobbyRoomUI = FindFirstObjectByType<LobbyRoomUI>(FindObjectsInactive.Include);
            if (waveHudUI == null) waveHudUI = FindFirstObjectByType<WaveHudUI>(FindObjectsInactive.Include);
            if (duelHudUI == null) duelHudUI = FindFirstObjectByType<DuelHudUI>(FindObjectsInactive.Include);
            if (winnerScreenUI == null) winnerScreenUI = FindFirstObjectByType<WinnerScreenUI>(FindObjectsInactive.Include);
            if (pauseMenuUI == null) pauseMenuUI = FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (musicManager == null) musicManager = FindFirstObjectByType<MusicManager>(FindObjectsInactive.Include);
            if (waveDraftFlow == null) waveDraftFlow = FindFirstObjectByType<WaveDraftFlowController>(FindObjectsInactive.Include);
        }
    }
}
