using MonsterKnight.Enemies;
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
        [SerializeField] private WaveSpawner waveSpawner;

        [Header("Solo Testing (Editor Only — Builds Always Require 2P!)")]
        [SerializeField] private bool allowSoloStartInEditor = true;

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
#if UNITY_EDITOR
                lobbyRoomUI.SetAllowSoloStart(allowSoloStartInEditor);
#else
                lobbyRoomUI.SetAllowSoloStart(false);
#endif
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

            if (pauseMenuUI != null && NetworkManager.Singleton.LocalClient?.PlayerObject != null)
            {
                TryBindLocalCursorToPause();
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

            if (pauseMenuUI != null)
            {
                pauseMenuUI.SetCanOpenCheck(() =>
                    (mainMenuUI == null || !mainMenuUI.IsVisible) &&
                    (lobbyRoomUI == null || !lobbyRoomUI.IsVisible) &&
                    (winnerScreenUI == null || !winnerScreenUI.IsVisible));
            }

            float savedVol = Mathf.Clamp01(PlayerPrefs.GetFloat("MonsterKnight_MasterVolume", 0.8f));
            bool savedMute = PlayerPrefs.GetInt("MonsterKnight_IsMuted", 0) == 1;
            ApplyGlobalAudio(savedVol, savedMute);
        }

        private void ApplyInitialMenuState()
        {
            pauseMenuUI?.Hide();
            mainMenuUI?.Show();
            lobbyRoomUI?.Hide();
            waveHudUI?.Hide();
            duelHudUI?.Hide();
            winnerScreenUI?.Hide();
            SetLocalCursorActive(false);
            musicManager?.ApplyMatchPhase(MatchPhase.Lobby);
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
                Debug.LogWarning("[MainGameMatchFlowBridge] Only the Host can start the match.");
                return;
            }

            if (matchManager != null && matchManager.IsSpawned)
            {
                matchManager.StartWavesPhase();
            }
            else
            {
                Debug.LogWarning("[MainGameMatchFlowBridge] MatchManager is not spawned yet! Entering Waves HUD directly for preview.");
                HandleMatchPhaseChanged(MatchPhase.Waves);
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
                    StartLocalWaveEncounter();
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

        private void StartLocalWaveEncounter()
        {
            if (waveSpawner == null)
            {
                waveSpawner = FindFirstObjectByType<WaveSpawner>(FindObjectsInactive.Include);
            }

            if (waveSpawner != null)
            {
                GameObject localObj = NetworkManager.Singleton?.LocalClient?.PlayerObject?.gameObject;
                if (localObj != null)
                {
                    waveSpawner.SetPlayerTarget(localObj.transform);
                }

                if (waveDraftFlow != null)
                {
                    waveDraftFlow.StartFlow();
                }
                else
                {
                    waveSpawner.StartWaveSequence();
                }
            }
            else if (waveDraftFlow != null)
            {
                waveDraftFlow.StartFlow();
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

        private void HandlePauseVolumeChanged(float effectiveVolume)
        {
            bool isMuted = effectiveVolume <= 0.0001f;
            float saved = isMuted ? Mathf.Max(0.05f, pauseMenuUI != null ? pauseMenuUI.SavedVolume : 0.8f) : Mathf.Clamp01(effectiveVolume);
            PlayerPrefs.SetFloat("MonsterKnight_MasterVolume", saved);
            PlayerPrefs.SetInt("MonsterKnight_IsMuted", isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyGlobalAudio(saved, isMuted);
            mainMenuUI?.SetMuteState(isMuted);
        }

        private void HandlePauseMuteChanged(bool muted)
        {
            float saved = Mathf.Max(0.05f, pauseMenuUI != null ? pauseMenuUI.SavedVolume : PlayerPrefs.GetFloat("MonsterKnight_MasterVolume", 0.8f));
            PlayerPrefs.SetInt("MonsterKnight_IsMuted", muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyGlobalAudio(saved, muted);
            mainMenuUI?.SetMuteState(muted);
        }

        private void HandleMainMenuMuteToggled(bool muted)
        {
            float saved = Mathf.Max(0.05f, PlayerPrefs.GetFloat("MonsterKnight_MasterVolume", 0.8f));
            PlayerPrefs.SetInt("MonsterKnight_IsMuted", muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyGlobalAudio(saved, muted);
            pauseMenuUI?.SetMuted(muted);
        }

        private void ApplyGlobalAudio(float masterVolume, bool muted)
        {
            float effective = muted ? 0f : Mathf.Clamp01(masterVolume);
            AudioListener.pause = false;
            AudioListener.volume = effective;
            // Keep Music/SFX scale at 1 so AudioListener.volume controls everything smoothly with zero double-attenuation.
            musicManager?.SetVolumeScale(1f);
            UiSfxPlayer.Instance?.SetVolumeScale(1f);
        }

        private void TryBindLocalCursorToPause()
        {
            if (pauseMenuUI == null) return;
            GameObject localObj = NetworkManager.Singleton?.LocalClient?.PlayerObject?.gameObject;
            if (localObj != null && localObj.TryGetComponent(out CursorController cursor))
            {
                cursor.IgnoreInternalPauseKey = true;
                pauseMenuUI.BindCursorController(cursor, syncInputEvents: false);

                // If the knight spawned while still in MainMenu / Lobby / WinnerScreen, keep mouse unlocked!
                bool inMenu = (mainMenuUI != null && mainMenuUI.IsVisible) ||
                              (lobbyRoomUI != null && lobbyRoomUI.IsVisible) ||
                              (winnerScreenUI != null && winnerScreenUI.IsVisible) ||
                              pauseMenuUI.IsVisible;
                if (inMenu && cursor.IsGameplayInputActive)
                {
                    cursor.SetGameplayInputActive(false);
                }
            }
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
                mainMenuUI.OnMuteToggled += HandleMainMenuMuteToggled;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked += HandleStartMatchClicked;
                lobbyRoomUI.OnLeaveClicked += HandleLeaveClicked;
            }

            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnLeaveMatchRequested += HandleLeaveClicked;
                pauseMenuUI.OnVolumeChanged += HandlePauseVolumeChanged;
                pauseMenuUI.OnMuteChanged += HandlePauseMuteChanged;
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
            else if (waveSpawner != null)
            {
                waveSpawner.OnAllWavesCleared += HandleAllWavesCompleted;
            }
        }

        private void Unsubscribe()
        {
            if (mainMenuUI != null)
            {
                mainMenuUI.OnSessionConnected -= HandleSessionConnected;
                mainMenuUI.OnMuteToggled -= HandleMainMenuMuteToggled;
            }

            if (lobbyRoomUI != null)
            {
                lobbyRoomUI.OnStartMatchClicked -= HandleStartMatchClicked;
                lobbyRoomUI.OnLeaveClicked -= HandleLeaveClicked;
            }

            if (pauseMenuUI != null)
            {
                pauseMenuUI.OnLeaveMatchRequested -= HandleLeaveClicked;
                pauseMenuUI.OnVolumeChanged -= HandlePauseVolumeChanged;
                pauseMenuUI.OnMuteChanged -= HandlePauseMuteChanged;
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
            if (waveSpawner != null)
            {
                waveSpawner.OnAllWavesCleared -= HandleAllWavesCompleted;
            }
        }

        [ContextMenu("Debug: Force Start Match Solo")]
        private void DebugForceStartSolo()
        {
            if (Application.isPlaying && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && matchManager != null && matchManager.IsSpawned)
            {
                matchManager.StartWavesPhase();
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
            if (waveSpawner == null) waveSpawner = FindFirstObjectByType<WaveSpawner>(FindObjectsInactive.Include);
        }
    }
}
