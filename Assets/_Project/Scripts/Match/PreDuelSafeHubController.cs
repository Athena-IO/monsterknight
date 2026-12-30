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
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }

            SyncedHubActive.OnValueChanged += (_, active) => SetBannerVisible(active);
            SetBannerVisible(SyncedHubActive.Value);
        }

        public override void OnNetworkDespawn()
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void Update()
        {
            if (IsServer && IsSpawned && SyncedHubActive.Value)
            {
                float next = Mathf.Max(0f, SyncedTimeRemaining.Value - Time.deltaTime);
                SyncedTimeRemaining.Value = next;

                if (next <= 0f)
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

        /// <summary>
        /// Any client can notify the server when finishing all 3 waves of a round so BOTH players
        /// safely enter the Pre-Duel Shop Hub without soft-locks!
        /// </summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestEnterSafeShopHubServerRpc()
        {
            if (!SyncedHubActive.Value && (matchManager == null || matchManager.CurrentPhase.Value == MatchPhase.Waves))
            {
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

            SyncedTimeRemaining.Value = shopDurationSeconds;
            SyncedHubActive.Value = true;

            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.Shop)
            {
                matchManager.SetPhase(MatchPhase.Shop);
            }

            IReadOnlyList<NetworkClient> clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                ulong clientId = clients[i].ClientId;
                bool isHost = clientId == NetworkManager.ServerClientId;
                Transform sp = isHost ? shopSpawnP1 : shopSpawnP2;
                Vector3 pos = sp != null ? sp.position : (isHost ? fallbackSpawnP1 : fallbackSpawnP2);
                Quaternion rot = sp != null ? sp.rotation : Quaternion.identity;

                EnterHubPlayerRpc(clientId, pos, rot);
            }
        }

        private void EndSafeShopAndStartDuel()
        {
            if (!IsServer) return;

            SyncedHubActive.Value = false;
            ExitHubAllRpc();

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
                SyncedHubActive.Value = false;
                ExitHubAllRpc();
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

            // Clear any leftover local wave enemies & inter-wave timers so nobody dies inside the Safe Shop!
            MonsterKnight.Enemies.WaveSpawner spawner = FindFirstObjectByType<MonsterKnight.Enemies.WaveSpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                spawner.StopInterWaveCountdown();
                spawner.ResetSpawner();
            }

            SetLocalCombatEnabled(localObj, false);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void ExitHubAllRpc()
        {
            ShopkeeperNpc[] npcs = FindObjectsByType<ShopkeeperNpc>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                npcs[i].ForceCloseWithoutRelocking();
            }

            GameObject localObj = NetworkManager?.LocalClient?.PlayerObject?.gameObject;
            if (localObj != null)
            {
                SetLocalCombatEnabled(localObj, true);
                if (localObj.TryGetComponent(out CursorController cursor))
                {
                    cursor.SetGameplayInputActive(true);
                }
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
