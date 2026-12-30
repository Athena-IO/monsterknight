using MonsterKnight.Combat;
using MonsterKnight.Economy;
using MonsterKnight.Enemies;
using MonsterKnight.Network;
using MonsterKnight.Player;
using MonsterKnight.UI;
using MonsterKnight.Upgrades;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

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
        private bool _needsWaveRetryForLocalPlayer;
        private bool _loggedPvPUnlockRecovery;
        private MatchPhase _lastAppliedPhase = MatchPhase.Lobby;
        private Coroutine _nextRoundRoutine;
        private GameObject _waveBannerObj;
        private Text _waveBannerText;
        private GameObject _roundOverBannerObj;
        private Text _roundOverTitleText;
        private Text _roundOverScoreText;
        private Text _roundOverHintText;
        private GameObject _scoreboardObj;
        private Text _scoreMyText;
        private Text _scoreCenterText;
        private Text _scoreOppText;
        private BestOfThreeMatchTracker _subscribedBestOfThree;
        private PostWaveUpgradeCardUI _upgradeCardUI;
        private CurrencyWallet _boundLocalWallet;
        private HealthComponent _boundLocalHealth;

        private void Awake()
        {
            AutoFindReferences();
        }

        private void Start()
        {
            AutoFindReferences();
            EnsureUpgradeCardUI();
            WireMenusAndAudio();
            BuildWaveCountdownBanner();
            BuildRoundOverBanner();
            BuildScoreboardBadge();
            BindBestOfThreeTracker();
            ApplyInitialMenuState();
        }

        private void OnEnable()
        {
            AutoFindReferences();
            Subscribe();
        }

        private void OnDisable()
        {
            if (_nextRoundRoutine != null)
            {
                StopCoroutine(_nextRoundRoutine);
                _nextRoundRoutine = null;
            }
            Unsubscribe();
        }

        private void Update()
        {
            if (NetworkManager.Singleton == null) return;

            if (matchManager == null && NetworkMatchManager.Instance != null)
            {
                matchManager = NetworkMatchManager.Instance;
                matchManager.OnPhaseChanged -= HandleMatchPhaseChanged;
                matchManager.OnPhaseChanged += HandleMatchPhaseChanged;
            }

            if (bestOfThree == null || _subscribedBestOfThree != bestOfThree)
            {
                BindBestOfThreeTracker();
            }

            if (lobbyRoomUI != null && lobbyRoomUI.IsVisible)
            {
                bool isHost = NetworkManager.Singleton.IsServer;
                int count = (matchManager != null && matchManager.IsSpawned)
                    ? Mathf.Max(matchManager.SyncedConnectedCount.Value, NetworkManager.Singleton.ConnectedClientsList.Count)
                    : NetworkManager.Singleton.ConnectedClientsList.Count;
#if UNITY_EDITOR
                lobbyRoomUI.SetAllowSoloStart(allowSoloStartInEditor);
#else
                lobbyRoomUI.SetAllowSoloStart(false);
#endif
                lobbyRoomUI.UpdatePlayers(count, isHost);
            }

            // Bulletproof phase poll: even if a Client missed the initial OnValueChanged callback or
            // reopened LobbyRoomUI right as Host clicked START MATCH, ALWAYS sync to server's MatchPhase!
            if (matchManager != null && matchManager.IsSpawned)
            {
                MatchPhase netPhase = matchManager.CurrentPhase.Value;
                bool lobbyStuckOpen = netPhase != MatchPhase.Lobby && lobbyRoomUI != null && lobbyRoomUI.IsVisible;
                bool menuStuckOpen = netPhase != MatchPhase.Lobby && mainMenuUI != null && mainMenuUI.IsVisible;
                if (!_hasSyncedPhase || netPhase != _lastAppliedPhase || lobbyStuckOpen || menuStuckOpen)
                {
                    HandleMatchPhaseChanged(netPhase);
                }

                if (netPhase == MatchPhase.Waves)
                {
                    GameObject localPlayerObj = NetworkManager.Singleton.LocalClient?.PlayerObject?.gameObject;
                    if (_needsWaveRetryForLocalPlayer && localPlayerObj != null)
                    {
                        _needsWaveRetryForLocalPlayer = false;
                        StartLocalWaveEncounter();
                    }
                    else if (waveSpawner != null && waveSpawner.PlayerTarget == null && localPlayerObj != null)
                    {
                        waveSpawner.SetPlayerTarget(localPlayerObj.transform);
                    }
                }
                else if (netPhase == MatchPhase.PvP)
                {
                    // Defensive fail-safe: guarantee local player (especially Client P2) is never stuck
                    // frozen during live PvP due to a missed RPC or prior Safe Shop lock.
                    EnsureLocalPlayerControlsUnlocked(logIfRecovered: !_loggedPvPUnlockRecovery);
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

            if (pauseMenuUI != null && NetworkManager.Singleton.LocalClient?.PlayerObject != null)
            {
                TryBindLocalCursorToPause();
                TryBindLocalWaveHudStats();
            }

            UpdateScoreboardVisibility();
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
                    (winnerScreenUI == null || !winnerScreenUI.IsVisible) &&
                    !PostWaveUpgradeCardUI.IsAnyOpen);
            }

            float savedVol = Mathf.Clamp01(PlayerPrefs.GetFloat("MonsterKnight_MasterVolume", 0.8f));
            bool savedMute = PlayerPrefs.GetInt("MonsterKnight_IsMuted", 0) == 1;
            ApplyGlobalAudio(savedVol, savedMute);
        }

        private void ApplyInitialMenuState()
        {
            _upgradeCardUI?.Hide();
            SetWaveBannerVisible(false);
            SetRoundOverBannerVisible(false);
            SetScoreboardVisible(false);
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

            bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            int count = (matchManager != null && matchManager.IsSpawned)
                ? Mathf.Max(matchManager.SyncedConnectedCount.Value, NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsList.Count : 1)
                : (NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsList.Count : 1);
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
#if UNITY_EDITOR
                bool soloMode = allowSoloStartInEditor && NetworkManager.Singleton.ConnectedClientsList.Count == 1;
                matchManager.SetSoloEditorTestMode(soloMode);
#endif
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
                if (_nextRoundRoutine != null)
                {
                    StopCoroutine(_nextRoundRoutine);
                    _nextRoundRoutine = null;
                }

                _upgradeCardUI?.Hide();
                if (waveSpawner != null)
                {
                    waveSpawner.StopInterWaveCountdown();
                    waveSpawner.ResetSequence();
                }

                ShopkeeperNpc[] npcs = FindObjectsByType<ShopkeeperNpc>(FindObjectsSortMode.None);
                for (int i = 0; i < npcs.Length; i++)
                {
                    npcs[i].ForceCloseWithoutRelocking();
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

                _duelHudBound = false;
                _hasSyncedPhase = false;
                _needsWaveRetryForLocalPlayer = false;
                _loggedPvPUnlockRecovery = false;
                _lastAppliedPhase = MatchPhase.Lobby;
                SetScoreboardVisible(false);

                if (matchManager != null)
                {
                    matchManager.SetSoloEditorTestMode(false);
                }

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
                    _loggedPvPUnlockRecovery = false;
                    SetRoundOverBannerVisible(false);
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    duelHudUI?.Hide();
                    waveHudUI?.Show();
                    SetLocalCursorActive(true);
                    EnsureLocalPlayerControlsUnlocked(logIfRecovered: false);
                    StartLocalWaveEncounter();
                    break;

                case MatchPhase.Shop:
                case MatchPhase.WaitingForOpponent:
                    _needsWaveRetryForLocalPlayer = false;
                    _loggedPvPUnlockRecovery = false;
                    _upgradeCardUI?.Hide();
                    SetWaveBannerVisible(false);
                    SetRoundOverBannerVisible(false);
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    duelHudUI?.Hide();
                    SetLocalCursorActive(true);
                    break;

                case MatchPhase.DuelCountdown:
                    _needsWaveRetryForLocalPlayer = false;
                    _loggedPvPUnlockRecovery = false;
                    _upgradeCardUI?.Hide();
                    SetWaveBannerVisible(false);
                    SetRoundOverBannerVisible(false);
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    waveHudUI?.Hide();
                    duelHudUI?.Show();
                    TryBindDuelHudHealths();
                    SetLocalCursorActive(true);
                    break;

                case MatchPhase.PvP:
                    _needsWaveRetryForLocalPlayer = false;
                    _upgradeCardUI?.Hide();
                    SetWaveBannerVisible(false);
                    SetRoundOverBannerVisible(false);
                    mainMenuUI?.Hide();
                    lobbyRoomUI?.Hide();
                    winnerScreenUI?.Hide();
                    waveHudUI?.Hide();
                    duelHudUI?.Show();
                    TryBindDuelHudHealths();
                    SetLocalCursorActive(true);
                    EnsureLocalPlayerControlsUnlocked(logIfRecovered: false);
                    break;

                case MatchPhase.MatchOver:
                    _upgradeCardUI?.Hide();
                    SetWaveBannerVisible(false);
                    SetRoundOverBannerVisible(false);
                    duelHudUI?.HideCountdown();
                    SetLocalCursorActive(false);
                    break;
            }

            RefreshScoreboardText();
            UpdateScoreboardVisibility();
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
                    _needsWaveRetryForLocalPlayer = false;
                }
                else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    // Wait for Client P2's PlayerObject to finish spawning so WaveSpawner resolves Arena_B around it.
                    _needsWaveRetryForLocalPlayer = true;
                    return;
                }

                // Best-of-3 mode always drives exact round wave slices (R1: 1-3, R2: 4-6, R3: 7-9)
                // with 3 random post-wave upgrade cards after every wave and the 5s inter-wave countdown.
                EnsureUpgradeCardUI();
                _upgradeCardUI?.Hide();
                waveSpawner.OnWaveCleared -= HandleWaveClearedForDraft;
                waveSpawner.OnWaveCleared += HandleWaveClearedForDraft;
                waveSpawner.SetPauseAfterWaveForDraft(_upgradeCardUI != null);

                int round = bestOfThree != null && bestOfThree.IsSpawned ? bestOfThree.CurrentRound.Value : 1;
                waveSpawner.StartRound(round);
            }
            else
            {
                _needsWaveRetryForLocalPlayer = true;
                Debug.LogWarning("[MainGameMatchFlowBridge] WaveSpawner not found in scene — run AUTO-SETUP Main_Game UI to spawn waves.");
            }
        }

        private void EnsureLocalPlayerControlsUnlocked(bool logIfRecovered)
        {
            if (NetworkManager.Singleton == null)
            {
                return;
            }

            bool modalOpen = (mainMenuUI != null && mainMenuUI.IsVisible) ||
                             (lobbyRoomUI != null && lobbyRoomUI.IsVisible) ||
                             (winnerScreenUI != null && winnerScreenUI.IsVisible) ||
                             (pauseMenuUI != null && pauseMenuUI.IsVisible) ||
                             ShopkeeperNpc.IsAnyOpen ||
                             PostWaveUpgradeCardUI.IsAnyOpen;
            if (modalOpen)
            {
                return;
            }

            GameObject localObj = NetworkManager.Singleton.LocalClient?.PlayerObject?.gameObject;
            if (localObj == null)
            {
                return;
            }

            if (localObj.TryGetComponent(out SecondWindRespawn sw) && sw.IsRespawning)
            {
                return;
            }

            bool recovered = false;
            if (localObj.TryGetComponent(out CharacterController cc) && !cc.enabled) { cc.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out FirstPersonLook look) && !look.enabled) { look.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out FirstPersonMotor motor) && !motor.enabled) { motor.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out PlayerDash dash) && !dash.enabled) { dash.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out MeleeAttack melee) && !melee.enabled) { melee.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out PlayerSwordSkills skills) && !skills.enabled) { skills.enabled = true; recovered = true; }
            if (localObj.TryGetComponent(out PlayerBlockParry blockParry) && !blockParry.enabled) { blockParry.enabled = true; recovered = true; }

            if (localObj.TryGetComponent(out CursorController cursor) && !cursor.IsGameplayInputActive)
            {
                cursor.SetGameplayInputActive(true);
                recovered = true;
            }

            if (recovered && logIfRecovered)
            {
                _loggedPvPUnlockRecovery = true;
                Debug.LogWarning("[MainGameMatchFlowBridge] Fail-safe unlocked disabled local player controls during active gameplay.");
            }
        }

        private void HandleRoundWavesCleared(int clearedRound)
        {
            SetWaveBannerVisible(false);
            HandleAllWavesCompleted();
        }

        private void HandleWaveClearedForDraft(int clearedWave)
        {
            if (matchManager != null && matchManager.IsSpawned && matchManager.CurrentPhase.Value != MatchPhase.Waves)
            {
                return;
            }

            EnsureUpgradeCardUI();
            if (_upgradeCardUI == null)
            {
                waveSpawner?.ProceedAfterWaveCleared(clearedWave);
                return;
            }

            SetWaveBannerVisible(false);
            SetLocalCursorActive(false);

            int total = waveSpawner != null && waveSpawner.TotalWaves > 0 ? waveSpawner.TotalWaves : 9;
            _upgradeCardUI.ShowRandomCards(clearedWave, total, card => HandleUpgradeCardPicked(clearedWave, card));
            UpdateScoreboardVisibility();
        }

        private void HandleUpgradeCardPicked(int clearedWave, UpgradeCardData card)
        {
            GameObject localObj = NetworkManager.Singleton?.LocalClient?.PlayerObject?.gameObject;
            if (localObj != null && card != null)
            {
                PlayerUpgradeReceiver receiver = localObj.GetComponent<PlayerUpgradeReceiver>();
                if (receiver != null)
                {
                    receiver.ApplyUpgrade(card);
                }
                else if (localObj.TryGetComponent(out RuntimePlayerStats stats))
                {
                    switch (card.statType)
                    {
                        case UpgradeStatType.MaxHealth: stats.AddMaxHp(card.upgradeAmount); break;
                        case UpgradeStatType.AttackDamage: stats.AddAttackDamage(card.upgradeAmount); break;
                        case UpgradeStatType.AttackSpeed: stats.AddAttackSpeed(card.upgradeAmount); break;
                        case UpgradeStatType.MoveSpeed: stats.AddMoveSpeed(card.upgradeAmount); break;
                    }
                }

                TryBindLocalWaveHudStats();
                if (waveHudUI != null && localObj.TryGetComponent(out HealthComponent hp))
                {
                    waveHudUI.SetHp(hp.CurrentHp, hp.MaxHp);
                }
            }

            bool otherModalOpen = (mainMenuUI != null && mainMenuUI.IsVisible) ||
                                  (lobbyRoomUI != null && lobbyRoomUI.IsVisible) ||
                                  (winnerScreenUI != null && winnerScreenUI.IsVisible) ||
                                  (pauseMenuUI != null && pauseMenuUI.IsVisible) ||
                                  ShopkeeperNpc.IsAnyOpen;
            if (!otherModalOpen && (matchManager == null || !matchManager.IsSpawned || matchManager.CurrentPhase.Value == MatchPhase.Waves))
            {
                SetLocalCursorActive(true);
            }

            UpdateScoreboardVisibility();
            waveSpawner?.ProceedAfterWaveCleared(clearedWave);
        }

        private void EnsureUpgradeCardUI()
        {
            if (_upgradeCardUI != null)
            {
                return;
            }

            _upgradeCardUI = FindFirstObjectByType<PostWaveUpgradeCardUI>(FindObjectsInactive.Include);
            if (_upgradeCardUI == null)
            {
                _upgradeCardUI = gameObject.AddComponent<PostWaveUpgradeCardUI>();
            }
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

        private void HandleRoundEnded(ulong winnerClientId, bool isDraw, int p1Score, int p2Score, int nextRound, bool isMatchOver)
        {
            if (isMatchOver)
            {
                // Final match end (2-0 / 2-1): WinnerScreenUI handles Victory/Defeat/Draw + clickable REMATCH via OnDuelEnded.
                SetRoundOverBannerVisible(false);
                return;
            }

            // Mid-match round end (e.g., 1-0 or 1-1 or Draw): show a NON-clickable banner on BOTH Host & Client
            // so nobody can click REMATCH or hit [R]/[Enter] during the 3.5s round-transition delay!
            string title;
            Color titleColor;
            if (isDraw)
            {
                title = "ROUND DRAW";
                titleColor = new Color(1f, 0.722f, 0f, 1f);
            }
            else
            {
                bool localWon = NetworkManager.Singleton != null && winnerClientId == NetworkManager.Singleton.LocalClientId;
                title = localWon ? "ROUND VICTORY" : "ROUND DEFEAT";
                titleColor = localWon ? new Color(0.267f, 1f, 0.102f, 1f) : new Color(1f, 0.231f, 0.306f, 1f);
            }

            bool localIsHost = IsLocalPlayerHost();
            string myTag = localIsHost ? "P1" : "P2";
            string oppTag = localIsHost ? "P2" : "P1";
            int myScore = localIsHost ? p1Score : p2Score;
            int oppScore = localIsHost ? p2Score : p1Score;

            ShowRoundOverBanner(
                title,
                titleColor,
                $"YOU ({myTag})  {myScore}/2   :   {oppScore}/2  OPP ({oppTag})",
                $"NEXT: ROUND {nextRound} WAVES STARTING...");
            RefreshScoreboardText();
            UpdateScoreboardVisibility();

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                if (_nextRoundRoutine != null) StopCoroutine(_nextRoundRoutine);
                _nextRoundRoutine = StartCoroutine(AdvanceToNextRoundRoutine());
            }
        }

        private void HandleRematchReset()
        {
            if (_nextRoundRoutine != null)
            {
                StopCoroutine(_nextRoundRoutine);
                _nextRoundRoutine = null;
            }

            _duelHudBound = false;
            _upgradeCardUI?.Hide();
            SetWaveBannerVisible(false);
            SetRoundOverBannerVisible(false);
            RefreshScoreboardText();
            UpdateScoreboardVisibility();
        }

        private System.Collections.IEnumerator AdvanceToNextRoundRoutine()
        {
            yield return new WaitForSeconds(3.5f);
            _nextRoundRoutine = null;

            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) yield break;
            if (matchManager != null && matchManager.IsSpawned && matchManager.CurrentPhase.Value == MatchPhase.Lobby) yield break;

            if (teleportController == null) teleportController = FindFirstObjectByType<PvPTeleportController>();
            teleportController?.TeleportBackToWaveArenas();

            if (matchManager != null && matchManager.IsSpawned)
            {
                matchManager.SetPhase(MatchPhase.Waves);
            }
        }

        private void HandleAllWavesCompleted()
        {
            // Each player notifies the Server when finishing all 3 waves of the round.
            // Server waits until ALL connected players finish before teleporting both to Safe Shop!
            if (safeHubController != null && safeHubController.IsSpawned)
            {
                int connectedCount = (matchManager != null && matchManager.IsSpawned)
                    ? matchManager.SyncedConnectedCount.Value
                    : (NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 1);
                if (connectedCount > 1 && _waveBannerObj != null && _waveBannerText != null)
                {
                    _waveBannerObj.SetActive(true);
                    _waveBannerText.text = "WAVES CLEARED! WAITING FOR OPPONENT...";
                }

                safeHubController.RequestEnterSafeShopHubServerRpc();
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

        private void TryBindLocalWaveHudStats()
        {
            GameObject localObj = NetworkManager.Singleton?.LocalClient?.PlayerObject?.gameObject;
            if (localObj == null || waveHudUI == null)
            {
                return;
            }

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

        private void HandleLocalCansChanged(int newTotal)
        {
            waveHudUI?.SetCans(newTotal);
        }

        private void HandleLocalHpChanged(float current, float max)
        {
            waveHudUI?.SetHp(current, max);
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
            if (waveSpawner != null)
            {
                waveSpawner.OnRoundWavesCleared += HandleRoundWavesCleared;
                waveSpawner.OnInterWaveCountdown += HandleInterWaveCountdown;
                waveSpawner.OnWaveStarted += HandleWaveStarted;
            }
            if (duelEndHandler != null)
            {
                duelEndHandler.OnRoundEnded += HandleRoundEnded;
            }
            if (rematchController != null)
            {
                rematchController.OnMatchReset += HandleRematchReset;
            }
            BindBestOfThreeTracker();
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
                waveSpawner.OnWaveCleared -= HandleWaveClearedForDraft;
                waveSpawner.OnRoundWavesCleared -= HandleRoundWavesCleared;
                waveSpawner.OnInterWaveCountdown -= HandleInterWaveCountdown;
                waveSpawner.OnWaveStarted -= HandleWaveStarted;
                waveSpawner.OnAllWavesCleared -= HandleAllWavesCompleted;
            }
            if (duelEndHandler != null)
            {
                duelEndHandler.OnRoundEnded -= HandleRoundEnded;
            }
            if (rematchController != null)
            {
                rematchController.OnMatchReset -= HandleRematchReset;
            }
            UnbindBestOfThreeTracker();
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
            rt.sizeDelta = new Vector2(580f, 52f);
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
            _waveBannerText.resizeTextForBestFit = true;
            _waveBannerText.resizeTextMinSize = 14;
            _waveBannerText.resizeTextMaxSize = 24;
            Shadow sh = txtGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);

            _waveBannerObj.SetActive(false);
        }

        private void SetWaveBannerVisible(bool visible)
        {
            if (_waveBannerObj != null) _waveBannerObj.SetActive(visible);
        }

        private void BuildRoundOverBanner()
        {
            GameObject canvasGo = new GameObject("RoundOverBanner_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _roundOverBannerObj = new GameObject("RoundOverCard");
            _roundOverBannerObj.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _roundOverBannerObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620f, 220f);
            Image bg = _roundOverBannerObj.AddComponent<Image>();
            bg.color = new Color(0.045f, 0.055f, 0.050f, 0.94f);
            Outline outline = _roundOverBannerObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _roundOverTitleText = CreateBannerLabel(_roundOverBannerObj.transform, "Title", font, 44, new Vector2(0f, 54f), new Vector2(580f, 60f), Color.white);
            _roundOverScoreText = CreateBannerLabel(_roundOverBannerObj.transform, "Score", font, 28, new Vector2(0f, -6f), new Vector2(580f, 40f), Color.white);
            _roundOverHintText = CreateBannerLabel(_roundOverBannerObj.transform, "Hint", font, 20, new Vector2(0f, -58f), new Vector2(580f, 34f), new Color(0.76f, 0.82f, 0.78f, 1f));

            _roundOverBannerObj.SetActive(false);
        }

        private static Text CreateBannerLabel(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 box, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        private void ShowRoundOverBanner(string title, Color titleColor, string scoreLine, string hintLine)
        {
            if (_roundOverBannerObj == null) return;
            _roundOverBannerObj.SetActive(true);
            if (_roundOverTitleText != null)
            {
                _roundOverTitleText.text = title;
                _roundOverTitleText.color = titleColor;
            }
            if (_roundOverScoreText != null) _roundOverScoreText.text = scoreLine;
            if (_roundOverHintText != null) _roundOverHintText.text = hintLine;
            Outline outline = _roundOverBannerObj.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(titleColor.r, titleColor.g, titleColor.b, 0.9f);
        }

        private void SetRoundOverBannerVisible(bool visible)
        {
            if (_roundOverBannerObj != null) _roundOverBannerObj.SetActive(visible);
        }

        private void BuildScoreboardBadge()
        {
            if (_scoreboardObj != null)
            {
                return;
            }

            GameObject canvasGo = new GameObject("ScoreboardBadge_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _scoreboardObj = new GameObject("ScoreboardBadge");
            _scoreboardObj.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _scoreboardObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            // Placed directly beneath WaveSignpostBanner (y=-92..-160) so zero overlap with
            // WavePanel (-28..-80), NextWaveBanner (-26..-78), SafeShopTimer (-24..-72),
            // WaveSignpostBanner (-92..-160), HP bars, StatusBadgeHud, CountdownText, or SkillCooldownHud.
            rt.anchoredPosition = new Vector2(0f, -168f);
            rt.sizeDelta = new Vector2(460f, 40f);

            Image bg = _scoreboardObj.AddComponent<Image>();
            bg.color = new Color(0.045f, 0.058f, 0.050f, 0.90f);
            bg.raycastTarget = false;

            Outline outline = _scoreboardObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Internal horizontal bands inside 460px width: [-224..-66], [-62..+62], [+66..+224]
            _scoreMyText = CreateScoreLabel(_scoreboardObj.transform, "MyScore", font, 17, new Vector2(-145f, 0f), new Vector2(158f, 34f), new Color(0.267f, 1f, 0.102f, 1f));
            _scoreCenterText = CreateScoreLabel(_scoreboardObj.transform, "RoundTag", font, 16, new Vector2(0f, 0f), new Vector2(124f, 34f), new Color(1f, 0.722f, 0f, 1f));
            _scoreOppText = CreateScoreLabel(_scoreboardObj.transform, "OppScore", font, 17, new Vector2(145f, 0f), new Vector2(158f, 34f), new Color(0f, 0.706f, 1f, 1f));

            RefreshScoreboardText();
            _scoreboardObj.SetActive(false);
        }

        private static Text CreateScoreLabel(Transform parent, string name, Font font, int size, Vector2 pos, Vector2 box, Color color)
        {
            Text t = CreateBannerLabel(parent, name, font, size, pos, box, color);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = size;
            return t;
        }

        private void BindBestOfThreeTracker()
        {
            if (bestOfThree == null)
            {
                bestOfThree = FindFirstObjectByType<BestOfThreeMatchTracker>();
            }

            if (_subscribedBestOfThree == bestOfThree)
            {
                return;
            }

            if (_subscribedBestOfThree != null)
            {
                _subscribedBestOfThree.OnScoreOrRoundChanged -= HandleScoreOrRoundChanged;
            }

            _subscribedBestOfThree = bestOfThree;
            if (_subscribedBestOfThree != null)
            {
                _subscribedBestOfThree.OnScoreOrRoundChanged -= HandleScoreOrRoundChanged;
                _subscribedBestOfThree.OnScoreOrRoundChanged += HandleScoreOrRoundChanged;
            }

            RefreshScoreboardText();
        }

        private void UnbindBestOfThreeTracker()
        {
            if (_subscribedBestOfThree != null)
            {
                _subscribedBestOfThree.OnScoreOrRoundChanged -= HandleScoreOrRoundChanged;
                _subscribedBestOfThree = null;
            }
        }

        private void HandleScoreOrRoundChanged(int p1Score, int p2Score, int round)
        {
            RefreshScoreboardText(p1Score, p2Score, round);
        }

        private void RefreshScoreboardText()
        {
            int p1 = (_subscribedBestOfThree != null && _subscribedBestOfThree.IsSpawned) ? _subscribedBestOfThree.Player1Score.Value : 0;
            int p2 = (_subscribedBestOfThree != null && _subscribedBestOfThree.IsSpawned) ? _subscribedBestOfThree.Player2Score.Value : 0;
            int round = (_subscribedBestOfThree != null && _subscribedBestOfThree.IsSpawned) ? _subscribedBestOfThree.CurrentRound.Value : 1;
            RefreshScoreboardText(p1, p2, round);
        }

        private void RefreshScoreboardText(int p1Score, int p2Score, int round)
        {
            if (_scoreMyText == null || _scoreCenterText == null || _scoreOppText == null)
            {
                return;
            }

            int clampedRound = Mathf.Clamp(round, 1, 3);
            bool localIsHost = IsLocalPlayerHost();
            string myTag = localIsHost ? "P1" : "P2";
            string oppTag = localIsHost ? "P2" : "P1";
            int myScore = localIsHost ? p1Score : p2Score;
            int oppScore = localIsHost ? p2Score : p1Score;

            _scoreMyText.text = $"YOU ({myTag})  {myScore}/2";
            _scoreCenterText.text = $"BO3  R{clampedRound}/3";
            _scoreOppText.text = $"{oppScore}/2  OPP ({oppTag})";
        }

        private void UpdateScoreboardVisibility()
        {
            if (_scoreboardObj == null)
            {
                return;
            }

            bool phaseAllows = false;
            if (matchManager != null && matchManager.IsSpawned)
            {
                MatchPhase phase = matchManager.CurrentPhase.Value;
                phaseAllows = phase == MatchPhase.Waves ||
                              phase == MatchPhase.Shop ||
                              phase == MatchPhase.WaitingForOpponent ||
                              phase == MatchPhase.DuelCountdown ||
                              phase == MatchPhase.PvP;
            }

            bool blockedByOverlay = (mainMenuUI != null && mainMenuUI.IsVisible) ||
                                    (lobbyRoomUI != null && lobbyRoomUI.IsVisible) ||
                                    (winnerScreenUI != null && winnerScreenUI.IsVisible) ||
                                    (pauseMenuUI != null && pauseMenuUI.IsVisible) ||
                                    ShopkeeperNpc.IsAnyOpen ||
                                    PostWaveUpgradeCardUI.IsAnyOpen ||
                                    (_roundOverBannerObj != null && _roundOverBannerObj.activeSelf);

            SetScoreboardVisible(phaseAllows && !blockedByOverlay);
        }

        private void SetScoreboardVisible(bool visible)
        {
            if (_scoreboardObj != null && _scoreboardObj.activeSelf != visible)
            {
                _scoreboardObj.SetActive(visible);
            }
        }

        private static bool IsLocalPlayerHost()
        {
            if (NetworkManager.Singleton == null)
            {
                return true;
            }

            return NetworkManager.Singleton.LocalClientId == NetworkManager.ServerClientId;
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
