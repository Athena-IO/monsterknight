using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using MonsterKnight.Network;
using MonsterKnight.Player;
using MonsterKnight.UI;
using MonsterKnight.Upgrades;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Single lightweight integration bridge for Main_Game.unity under Photon Fusion 2 (Shared Mode).
    /// Connects Track A (RelayHostJoin/FusionRunner, NetworkMatchManager, PvPDuelCountdown, BestOfThree, SafeShopHub, Rematch)
    /// to Track B's UI/Audio prefabs.
    /// </summary>
    public class MainGameMatchFlowBridge : MonoBehaviour
    {
        [Header("Track A — Network & Match Core")]
        [SerializeField] private RelayHostJoin relayHostJoin;
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private PvPDuelCountdown duelCountdown;
        [SerializeField] private PvPTeleportController teleportController;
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
        private bool _hasSyncedPhase;
        private MatchPhase _lastAppliedPhase = MatchPhase.Lobby;
        private Coroutine _nextRoundRoutine;
        private GameObject _waveBannerObj;
        private Text _waveBannerText;
        private CurrencyWallet _boundLocalWallet;
        private HealthComponent _boundLocalHealth;

        private void Awake()
        {
            AutoFindReferences();
        }

        private void Start()
        {
            AutoFindReferences();
            WireMenusAndAudio();
            ApplyInitialMenuState();
            BuildWaveCountdownBanner();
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
            NetworkRunner runner = RelayHostJoin.ActiveRunner;
            if (runner == null || !runner.IsRunning) return;

            if (matchManager == null && NetworkMatchManager.Instance != null)
            {
                matchManager = NetworkMatchManager.Instance;
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
                matchManager.OnPhaseChanged += HandleMatchPhaseChanged;
            }

            if (lobbyRoomUI != null && lobbyRoomUI.IsVisible)
            {
                bool isHost = relayHostJoin != null ? relayHostJoin.IsHost : runner.IsSharedModeMasterClient;
                int relayCount = relayHostJoin != null ? relayHostJoin.ConnectedPlayerCount : 1;
                int count = (matchManager != null && matchManager.IsSpawned)
                    ? Mathf.Max(matchManager.SyncedConnectedCount.Value, relayCount)
                    : relayCount;
#if UNITY_EDITOR
                lobbyRoomUI.SetAllowSoloStart(allowSoloStartInEditor);
#else
                lobbyRoomUI.SetAllowSoloStart(false);
#endif
                lobbyRoomUI.UpdatePlayers(count, isHost);
            }

            if (matchManager != null && matchManager.IsSpawned)
            {
                MatchPhase netPhase = matchManager.CurrentPhase.Value;
                bool lobbyStuckOpen = netPhase != MatchPhase.Lobby && lobbyRoomUI != null && lobbyRoomUI.IsVisible;
                bool menuStuckOpen = netPhase != MatchPhase.Lobby && mainMenuUI != null && mainMenuUI.IsVisible;
                if (!_hasSyncedPhase || netPhase != _lastAppliedPhase || lobbyStuckOpen || menuStuckOpen)
                {
                    _hasSyncedPhase = true;
                    HandleMatchPhaseChanged(netPhase);
                }
            }

            if (matchManager != null && matchManager.IsSpawned &&
                (matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown || matchManager.CurrentPhase.Value == MatchPhase.PvP))
            {
                if (!_duelHudBound)
                {
                    TryBindDuelHudHealths();
                }
            }

            if (pauseMenuUI != null && NetworkKnightOwner.LocalKnight != null)
            {
                TryBindLocalCursorToPause();
                TryBindLocalWaveHudStats();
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

            if (matchManager == null) matchManager = NetworkMatchManager.Instance ?? FindFirstObjectByType<NetworkMatchManager>();
            if (matchManager != null && matchManager.IsSpawned && matchManager.CurrentPhase.Value != MatchPhase.Lobby)
            {
                HandleMatchPhaseChanged(matchManager.CurrentPhase.Value);
                return;
            }

            bool isHost = relayHostJoin != null && relayHostJoin.IsHost;
            int relayCount = relayHostJoin != null ? relayHostJoin.ConnectedPlayerCount : 1;
            int count = (matchManager != null && matchManager.IsSpawned)
                ? Mathf.Max(matchManager.SyncedConnectedCount.Value, relayCount)
                : relayCount;
            lobbyRoomUI?.Show(joinCode, isHost, count);
            SetLocalCursorActive(false);
        }

        private void HandleStartMatchClicked()
        {
            bool isHost = (matchManager != null && matchManager.IsServer) || (relayHostJoin != null && relayHostJoin.IsHost);
            if (!isHost)
            {
                Debug.LogWarning("[MainGameMatchFlowBridge] Only the Host/Master can start the match.");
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

                _hasSyncedPhase = false;
                _lastAppliedPhase = MatchPhase.Lobby;
                ApplyInitialMenuState();
            }
            finally
            {
                _isLeaving = false;
            }
        }

        private void HandleMatchPhaseChanged(MatchPhase phase)
        {
            bool uiStuck = phase != MatchPhase.Lobby &&
                           ((lobbyRoomUI != null && lobbyRoomUI.IsVisible) || (mainMenuUI != null && mainMenuUI.IsVisible));
            if (_hasSyncedPhase && _lastAppliedPhase == phase && !uiStuck)
            {
                return;
            }

            _lastAppliedPhase = phase;
            _hasSyncedPhase = true;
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
                    SetWaveBannerVisible(false);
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
                if (NetworkKnightOwner.LocalKnight != null)
                {
                    waveSpawner.SetPlayerTarget(NetworkKnightOwner.LocalKnight.transform);
                }

                if (waveDraftFlow != null)
                {
                    waveDraftFlow.StartFlow();
                }
                else
                {
                    int round = bestOfThree != null && bestOfThree.IsSpawned ? bestOfThree.CurrentRound.Value : 1;
                    waveSpawner.StartRound(round);
                }
            }
            else if (waveDraftFlow != null)
            {
                waveDraftFlow.StartFlow();
            }
        }

        private void HandleRoundWavesCleared(int clearedRound)
        {
            SetWaveBannerVisible(false);
            HandleAllWavesCompleted();
        }

        private void HandleInterWaveCountdown(int nextWaveNumber, float remainingSeconds)
        {
            if (_waveBannerObj == null || _waveBannerText == null)
            {
                return;
            }

            if (remainingSeconds <= 0.05f || nextWaveNumber <= 0)
            {
                _waveBannerObj.SetActive(false);
                return;
            }

            int total = waveSpawner != null && waveSpawner.TotalWaves > 0 ? waveSpawner.TotalWaves : 9;
            int secs = Mathf.CeilToInt(remainingSeconds);
            _waveBannerObj.SetActive(true);
            _waveBannerText.text = $"NEXT WAVE ({nextWaveNumber}/{total}) IN  {secs}s";
        }

        private void HandleWaveStarted(int waveNumber, Vector3 _)
        {
            SetWaveBannerVisible(false);
            if (waveHudUI != null)
            {
                int total = waveSpawner != null && waveSpawner.TotalWaves > 0 ? waveSpawner.TotalWaves : 9;
                waveHudUI.SetWave(waveNumber, total);
            }
        }

        private void HandleDuelEnded(ulong winnerClientId, bool isDraw)
        {
            if (bestOfThree == null || !bestOfThree.IsSpawned)
            {
                return;
            }

            bool matchOver;
            if (bestOfThree.IsServer)
            {
                matchOver = bestOfThree.RecordDuelResultServer(winnerClientId, isDraw);
            }
            else
            {
                matchOver = bestOfThree.Player1Score.Value >= BestOfThreeMatchTracker.PointsToWinMatch ||
                            bestOfThree.Player2Score.Value >= BestOfThreeMatchTracker.PointsToWinMatch;
            }

            if (winnerScreenUI != null)
            {
                ulong localId = NetworkKnightOwner.LocalKnight != null
                    ? NetworkKnightOwner.LocalKnight.OwnerClientId
                    : (relayHostJoin != null ? relayHostJoin.LocalPlayerId : NetworkMatchManager.NoWinnerClientId);

                string score = $"SCORE  P1 {bestOfThree.Player1Score.Value} : {bestOfThree.Player2Score.Value} P2";
                WinnerScreenUI.ResultType res = isDraw
                    ? WinnerScreenUI.ResultType.Draw
                    : (winnerClientId == localId
                        ? WinnerScreenUI.ResultType.Victory
                        : WinnerScreenUI.ResultType.Defeat);
                winnerScreenUI.ShowResult(res, matchOver ? $"FINAL MATCH • {score}" : $"ROUND OVER • {score}  (Next Waves Coming...)");
            }

            if (bestOfThree.IsServer && !matchOver)
            {
                if (_nextRoundRoutine != null) StopCoroutine(_nextRoundRoutine);
                _nextRoundRoutine = StartCoroutine(AdvanceToNextRoundRoutine());
            }
        }

        private System.Collections.IEnumerator AdvanceToNextRoundRoutine()
        {
            yield return new WaitForSeconds(3.5f);
            _nextRoundRoutine = null;

            if (matchManager == null || !matchManager.IsServer) yield break;

            if (teleportController == null) teleportController = FindFirstObjectByType<PvPTeleportController>();
            teleportController?.TeleportBackToWaveArenas();

            if (matchManager != null && matchManager.IsSpawned)
            {
                matchManager.SetPhase(MatchPhase.Waves);
            }
        }

        private void HandleAllWavesCompleted()
        {
            if (safeHubController != null && safeHubController.IsSpawned)
            {
                safeHubController.RequestEnterSafeShopHubServerRpc();
            }
            else if (matchManager != null && matchManager.IsSpawned && matchManager.IsServer)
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
            musicManager?.SetVolumeScale(1f);
            UiSfxPlayer.Instance?.SetVolumeScale(1f);
        }

        private void TryBindLocalCursorToPause()
        {
            if (pauseMenuUI == null || NetworkKnightOwner.LocalKnight == null) return;
            if (NetworkKnightOwner.LocalKnight.TryGetComponent(out CursorController cursor))
            {
                cursor.IgnoreInternalPauseKey = true;
                pauseMenuUI.BindCursorController(cursor, syncInputEvents: false);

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

        private void TryBindLocalWaveHudStats()
        {
            if (NetworkKnightOwner.LocalKnight == null || waveHudUI == null)
            {
                return;
            }

            GameObject localObj = NetworkKnightOwner.LocalKnight.gameObject;
            if (localObj.TryGetComponent(out CurrencyWallet wallet) && wallet != _boundLocalWallet)
            {
                if (_boundLocalWallet != null) _boundLocalWallet.OnChanged -= HandleLocalCansChanged;
                _boundLocalWallet = wallet;
                _boundLocalWallet.OnChanged += HandleLocalCansChanged;
                waveHudUI.SetCans(_boundLocalWallet.ClassicCans);
            }

            if (localObj.TryGetComponent(out HealthComponent health) && health != _boundLocalHealth)
            {
                if (_boundLocalHealth != null) _boundLocalHealth.OnHealthChanged -= HandleLocalHpChanged;
                _boundLocalHealth = health;
                _boundLocalHealth.OnHealthChanged += HandleLocalHpChanged;
                waveHudUI.SetHp(_boundLocalHealth.CurrentHp, _boundLocalHealth.MaxHp);
            }
        }

        private void HandleLocalCansChanged(int newTotal) => waveHudUI?.SetCans(newTotal);
        private void HandleLocalHpChanged(float current, float max) => waveHudUI?.SetHp(current, max);

        private void TryBindDuelHudHealths()
        {
            if (duelHudUI == null || NetworkKnightOwner.LocalKnight == null)
            {
                return;
            }

            NetworkPlayerHealth localHp = NetworkKnightOwner.LocalKnight.GetComponent<NetworkPlayerHealth>();
            NetworkPlayerHealth opponentHp = null;
            PlayerDash localDash = NetworkKnightOwner.LocalKnight.GetComponent<PlayerDash>();

            var knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight != null && knight != NetworkKnightOwner.LocalKnight)
                {
                    opponentHp = knight.GetComponent<NetworkPlayerHealth>();
                    break;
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
            if (NetworkKnightOwner.LocalKnight != null && NetworkKnightOwner.LocalKnight.TryGetComponent(out CursorController cursor))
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

            if (waveSpawner != null)
            {
                waveSpawner.OnRoundWavesCleared += HandleRoundWavesCleared;
                waveSpawner.OnInterWaveCountdown += HandleInterWaveCountdown;
                waveSpawner.OnWaveStarted += HandleWaveStarted;
                if (waveDraftFlow == null)
                {
                    waveSpawner.OnAllWavesCleared += HandleAllWavesCompleted;
                }
            }

            if (duelEndHandler != null)
            {
                duelEndHandler.OnDuelEnded += HandleDuelEnded;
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
                waveSpawner.OnRoundWavesCleared -= HandleRoundWavesCleared;
                waveSpawner.OnInterWaveCountdown -= HandleInterWaveCountdown;
                waveSpawner.OnWaveStarted -= HandleWaveStarted;
                waveSpawner.OnAllWavesCleared -= HandleAllWavesCompleted;
            }

            if (duelEndHandler != null)
            {
                duelEndHandler.OnDuelEnded -= HandleDuelEnded;
            }

            if (_boundLocalWallet != null)
            {
                _boundLocalWallet.OnChanged -= HandleLocalCansChanged;
                _boundLocalWallet = null;
            }

            if (_boundLocalHealth != null)
            {
                _boundLocalHealth.OnHealthChanged -= HandleLocalHpChanged;
                _boundLocalHealth = null;
            }
        }

        private void BuildWaveCountdownBanner()
        {
            GameObject canvasGo = new GameObject("WaveCountdownBanner_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _waveBannerObj = new GameObject("NextWaveBanner");
            _waveBannerObj.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _waveBannerObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -26f);
            rt.sizeDelta = new Vector2(460f, 52f);
            Image bg = _waveBannerObj.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.055f, 0.90f);
            Outline outline = _waveBannerObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(_waveBannerObj.transform, false);
            RectTransform trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _waveBannerText = txtGo.AddComponent<Text>();
            _waveBannerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _waveBannerText.fontSize = 24;
            _waveBannerText.fontStyle = FontStyle.Bold;
            _waveBannerText.color = new Color(0.267f, 1f, 0.102f, 1f);
            _waveBannerText.alignment = TextAnchor.MiddleCenter;
            Shadow sh = txtGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);

            _waveBannerObj.SetActive(false);
        }

        private void SetWaveBannerVisible(bool visible)
        {
            if (_waveBannerObj != null) _waveBannerObj.SetActive(visible);
        }

        [ContextMenu("Debug: Force Start Match Solo")]
        private void DebugForceStartSolo()
        {
            if (Application.isPlaying && matchManager != null && matchManager.IsSpawned && matchManager.IsServer)
            {
                matchManager.StartWavesPhase();
            }
        }

        private void AutoFindReferences()
        {
            if (relayHostJoin == null) relayHostJoin = FindFirstObjectByType<RelayHostJoin>();
            if (matchManager == null) matchManager = FindFirstObjectByType<NetworkMatchManager>();
            if (duelCountdown == null) duelCountdown = FindFirstObjectByType<PvPDuelCountdown>();
            if (teleportController == null) teleportController = FindFirstObjectByType<PvPTeleportController>();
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
