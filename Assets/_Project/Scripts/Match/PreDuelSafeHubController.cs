using System.Collections.Generic;
using MonsterKnight.Combat;
using MonsterKnight.Network;
using MonsterKnight.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Server-authoritative Pre-Duel Safe Shop Hub Controller (goes on MatchManager):
    /// - Teleports both players into the safe Shop area after every 3 waves.
    /// - Disables ALL attacking / skills / blocking / dashing so players can ONLY walk around
    ///   and interact with the ShopkeeperNpc ([E]).
    /// - Shows a clean 60-second countdown timer ("DUEL IN: 0:45").
    /// - When the 60s timer ends (or both players click READY FOR DUEL), re-enables combat
    ///   and transitions to MatchPhase.DuelCountdown so PvPTeleportController moves everyone
    ///   to Center_PvP_Arena!
    /// </summary>
    public class PreDuelSafeHubController : NetworkBehaviour
    {
        [Header("Shop Hub Settings")]
        [Min(5f)] [SerializeField] private float shopDurationSeconds = 60f;
        [SerializeField] private NetworkMatchManager matchManager;
        [SerializeField] private Transform shopSpawnP1;
        [SerializeField] private Transform shopSpawnP2;
        [SerializeField] private Vector3 fallbackSpawnP1 = new Vector3(-2.5f, 1f, -3f);
        [SerializeField] private Vector3 fallbackSpawnP2 = new Vector3(2.5f, 1f, -3f);

        public readonly NetworkVariable<float> SyncedTimeRemaining = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> SyncedHubActive = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private GameObject _bannerObj;
        private Text _timerText;
        private float _serverTimeRemainingLocal;
        private float _nextTimerPublishAt;
        private readonly HashSet<ulong> _clientsClearedWaves = new HashSet<ulong>();

        private void Awake()
        {
            if (matchManager == null) matchManager = GetComponent<NetworkMatchManager>() ?? FindFirstObjectByType<NetworkMatchManager>();
            BuildTimerBanner();
            SetBannerVisible(false);
        }

        public override void OnNetworkSpawn()
        {
            if (matchManager == null) matchManager = GetComponent<NetworkMatchManager>() ?? FindFirstObjectByType<NetworkMatchManager>();
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }

            SyncedHubActive.OnValueChanged -= HandleHubActiveChanged;
            SyncedHubActive.OnValueChanged += HandleHubActiveChanged;
            _clientsClearedWaves.Clear();
            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            }
            SetBannerVisible(SyncedHubActive.Value);
        }

        public override void OnNetworkDespawn()
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            if (NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }

            _clientsClearedWaves.Clear();
            SyncedHubActive.OnValueChanged -= HandleHubActiveChanged;
            SetBannerVisible(false);
            CloseAllShopkeeperUis();
        }

        private void Update()
        {
            if (IsServer && IsSpawned && SyncedHubActive.Value)
            {
                _serverTimeRemainingLocal = Mathf.Max(0f, _serverTimeRemainingLocal - Time.deltaTime);
                if (_serverTimeRemainingLocal <= 0f || Time.unscaledTime >= _nextTimerPublishAt)
                {
                    _nextTimerPublishAt = Time.unscaledTime + 0.25f;
                    SyncedTimeRemaining.Value = _serverTimeRemainingLocal;
                }

                if (_serverTimeRemainingLocal <= 0f)
                {
                    EndSafeShopAndStartDuel();
                }
            }

            if (_timerText != null && SyncedHubActive.Value)
            {
                int totalSec = Mathf.CeilToInt(SyncedTimeRemaining.Value);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                _timerText.text = $"SAFE SHOP • DUEL IN  {mins}:{secs:00}   ([E] MERCHANT)";
            }
        }

        private void HandleHubActiveChanged(bool previous, bool active)
        {
            SetBannerVisible(active);
        }

        /// <summary>
        /// Each client notifies the server when finishing all 3 waves of the current round.
        /// Both connected players must finish before anyone is teleported into the Pre-Duel Safe Shop Hub.
        /// </summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestEnterSafeShopHubServerRpc(RpcParams rpcParams = default)
        {
            if (SyncedHubActive.Value || (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.Waves))
            {
                return;
            }

            ulong senderId = rpcParams.Receive.SenderClientId;
            _clientsClearedWaves.Add(senderId);

            int required = 1;
            int cleared = _clientsClearedWaves.Count;
            if (NetworkManager != null)
            {
                IReadOnlyList<ulong> ids = NetworkManager.ConnectedClientsIds;
                required = Mathf.Max(1, ids.Count);
                cleared = 0;
                for (int i = 0; i < ids.Count; i++)
                {
                    if (_clientsClearedWaves.Contains(ids[i]))
                    {
                        cleared++;
                    }
                }
            }

            if (cleared >= required)
            {
                _clientsClearedWaves.Clear();
                StartSafeShopHubServer();
            }
            else
            {
                Debug.Log($"[PreDuelSafeHubController] Player {senderId} cleared waves ({cleared}/{required}). Waiting for opponent before entering Safe Shop.");
            }
        }

        private void HandleClientDisconnected(ulong disconnectedClientId)
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            _clientsClearedWaves.Remove(disconnectedClientId);

            if (SyncedHubActive.Value || NetworkManager == null)
            {
                return;
            }

            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.Waves)
            {
                return;
            }

            int remaining = 0;
            int cleared = 0;
            IReadOnlyList<ulong> ids = NetworkManager.ConnectedClientsIds;
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == disconnectedClientId)
                {
                    continue;
                }

                remaining++;
                if (_clientsClearedWaves.Contains(ids[i]))
                {
                    cleared++;
                }
            }

            if (remaining > 0 && cleared >= remaining)
            {
                _clientsClearedWaves.Clear();
                StartSafeShopHubServer();
            }
        }

        /// <summary>
        /// Server-only: starts the 60s Safe Shop Hub, teleports both players in, and locks attacks.
        /// </summary>
        public void StartSafeShopHubServer()
        {
            if (!IsServer || !IsSpawned || NetworkManager == null)
            {
                return;
            }

            _clientsClearedWaves.Clear();
            _serverTimeRemainingLocal = shopDurationSeconds;
            _nextTimerPublishAt = Time.unscaledTime + 0.25f;
            SyncedTimeRemaining.Value = shopDurationSeconds;
            SyncedHubActive.Value = true;

            PvPDuelCountdown duelCountdown = GetComponent<PvPDuelCountdown>() ?? FindFirstObjectByType<PvPDuelCountdown>();
            if (duelCountdown != null)
            {
                duelCountdown.ResetCountdown();
            }

            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.Shop)
            {
                matchManager.SetPhase(MatchPhase.Shop);
            }

            Vector3 p1Pos = shopSpawnP1 != null ? shopSpawnP1.position : fallbackSpawnP1;
            Vector3 p2Pos = shopSpawnP2 != null ? shopSpawnP2.position : fallbackSpawnP2;
            Quaternion p1Rot = shopSpawnP1 != null ? shopSpawnP1.rotation : Quaternion.identity;
            Quaternion p2Rot = shopSpawnP2 != null ? shopSpawnP2.rotation : Quaternion.identity;

            // Runtime safety against overlapping shop spawn transforms in scene.
            if ((p1Pos - p2Pos).sqrMagnitude < 0.25f)
            {
                p1Pos += new Vector3(-2.0f, 0f, 0f);
                p2Pos += new Vector3(2.0f, 0f, 0f);
            }

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                ulong clientId = clients[i].ClientId;
                bool isHost = clientId == NetworkManager.ServerClientId;
                Vector3 pos = isHost ? p1Pos : p2Pos;
                Quaternion rot = isHost ? p1Rot : p2Rot;

                EnterHubPlayerRpc(clientId, pos, rot);
            }
        }

        /// <summary>
        /// Server-only: closes Safe Shop Hub cleanly on full Rematch or abort.
        /// </summary>
        public void ResetHubForRematchServer()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            _clientsClearedWaves.Clear();
            _serverTimeRemainingLocal = 0f;
            SyncedTimeRemaining.Value = 0f;
            SyncedHubActive.Value = false;
            ExitHubAllRpc(unlockCombat: true);
        }

        private void EndSafeShopAndStartDuel()
        {
            if (!IsServer) return;

            _serverTimeRemainingLocal = 0f;
            SyncedTimeRemaining.Value = 0f;
            SyncedHubActive.Value = false;
            // Do NOT unlock combat when entering DuelCountdown — PvPDuelCountdown owns locking during 3-2-1!
            ExitHubAllRpc(unlockCombat: false);

            if (matchManager != null)
            {
                matchManager.SetPhase(MatchPhase.DuelCountdown);
            }
        }

        private void HandlePhaseChanged(MatchPhase nextPhase)
        {
            if (!IsServer) return;

            if (nextPhase == MatchPhase.Shop && !SyncedHubActive.Value)
            {
                StartSafeShopHubServer();
            }
            else if (nextPhase == MatchPhase.DuelCountdown && SyncedHubActive.Value)
            {
                _serverTimeRemainingLocal = 0f;
                SyncedTimeRemaining.Value = 0f;
                SyncedHubActive.Value = false;
                ExitHubAllRpc(unlockCombat: false);
            }
            else if ((nextPhase == MatchPhase.Lobby || nextPhase == MatchPhase.Waves || nextPhase == MatchPhase.PvP || nextPhase == MatchPhase.MatchOver) && SyncedHubActive.Value)
            {
                _clientsClearedWaves.Clear();
                _serverTimeRemainingLocal = 0f;
                SyncedTimeRemaining.Value = 0f;
                SyncedHubActive.Value = false;
                ExitHubAllRpc(unlockCombat: nextPhase == MatchPhase.Waves || nextPhase == MatchPhase.PvP);
            }
            else if (nextPhase == MatchPhase.Lobby || nextPhase == MatchPhase.Waves || nextPhase == MatchPhase.MatchOver)
            {
                _clientsClearedWaves.Clear();
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void EnterHubPlayerRpc(ulong targetClientId, Vector3 pos, Quaternion rot)
        {
            if (NetworkManager == null || NetworkManager.LocalClientId != targetClientId) return;
            GameObject localObj = NetworkManager.LocalClient?.PlayerObject?.gameObject;
            if (localObj == null) return;

            if (localObj.TryGetComponent(out FirstPersonMotor motor)) motor.Teleport(pos, rot);
            else localObj.transform.SetPositionAndRotation(pos, rot);

            // Reset Ready flag so players must explicitly click Ready for THIS round's duel!
            if (localObj.TryGetComponent(out PlayerMatchProgress progress))
            {
                progress.SetReadyForPvP(false);
            }

            // Clear lingering wave enemies, timers, debuffs, active skills & block so nobody dies inside the Safe Shop!
            MonsterKnight.Enemies.WaveSpawner spawner = FindFirstObjectByType<MonsterKnight.Enemies.WaveSpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                spawner.StopInterWaveCountdown();
                spawner.ResetSpawner();
            }

            if (localObj.TryGetComponent(out NetworkSkillSync skillSync))
            {
                skillSync.ClearCombatStateForNewRound();
            }
            else if (localObj.TryGetComponent(out SwordEnchantSystem enchants))
            {
                enchants.ClearIncomingDebuffs();
            }

            if (localObj.TryGetComponent(out NetworkPvPCombat pvpCombat))
            {
                pvpCombat.ClearLastServerHit();
            }

            if (localObj.TryGetComponent(out SecondWindRespawn secondWind))
            {
                secondWind.SetWavePhaseActive(false);
            }

            if (localObj.TryGetComponent(out HealthComponent health))
            {
                health.ResetHealth();
            }

            SetLocalCombatEnabled(localObj, false);

            if (localObj.TryGetComponent(out CursorController cursor))
            {
                cursor.SetGameplayInputActive(true);
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ExitHubAllRpc(bool unlockCombat)
        {
            CloseAllShopkeeperUis();

            GameObject localObj = NetworkManager?.LocalClient?.PlayerObject?.gameObject;
            if (localObj != null)
            {
                // Race guard: never re-enable combat if DuelCountdown has already arrived on this client!
                bool inCountdown = matchManager != null && matchManager.CurrentPhase.Value == MatchPhase.DuelCountdown;
                if (unlockCombat && !inCountdown)
                {
                    SetLocalCombatEnabled(localObj, true);
                }

                if (localObj.TryGetComponent(out CursorController cursor))
                {
                    cursor.SetGameplayInputActive(true);
                }
            }
        }

        private static void CloseAllShopkeeperUis()
        {
            ShopkeeperNpc[] npcs = FindObjectsByType<ShopkeeperNpc>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                npcs[i].ForceCloseWithoutRelocking();
            }
        }

        private static void SetLocalCombatEnabled(GameObject playerObj, bool enabledState)
        {
            if (playerObj.TryGetComponent(out MeleeAttack melee)) melee.enabled = enabledState;
            if (playerObj.TryGetComponent(out PlayerSwordSkills skills)) skills.enabled = enabledState;
            if (playerObj.TryGetComponent(out PlayerBlockParry block))
            {
                if (!enabledState) block.CancelBlock();
                block.enabled = enabledState;
            }
            if (playerObj.TryGetComponent(out PlayerDash dash)) dash.enabled = enabledState;
        }

        private void BuildTimerBanner()
        {
            GameObject canvasGo = new GameObject("SafeShopTimer_Canvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _bannerObj = new GameObject("TimerBanner");
            _bannerObj.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _bannerObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(560f, 48f);
            Image bg = _bannerObj.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.055f, 0.90f);
            Outline outline = _bannerObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.267f, 1f, 0.102f, 0.9f);

            GameObject txtGo = new GameObject("TimerText");
            txtGo.transform.SetParent(_bannerObj.transform, false);
            RectTransform trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            _timerText = txtGo.AddComponent<Text>();
            _timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _timerText.fontSize = 22;
            _timerText.fontStyle = FontStyle.Bold;
            _timerText.color = new Color(0.267f, 1f, 0.102f, 1f);
            _timerText.alignment = TextAnchor.MiddleCenter;
        }

        private void SetBannerVisible(bool visible)
        {
            if (_bannerObj != null) _bannerObj.SetActive(visible);
        }

        [ContextMenu("Debug: Start 60s Safe Shop Hub Now")]
        private void DebugStartHub()
        {
            if (Application.isPlaying && IsServer)
            {
                StartSafeShopHubServer();
            }
        }
    }
}
