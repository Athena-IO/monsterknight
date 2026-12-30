using System.Collections.Generic;
using Fusion;
using MonsterKnight.Combat;
using MonsterKnight.Network;
using MonsterKnight.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Master-authoritative Pre-Duel Safe Shop Hub Controller (goes on MatchManager) under Photon Fusion 2.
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

        [Networked]
        private float NetTimeRemaining { get; set; }

        [Networked, OnChangedRender(nameof(HandleHubActiveRender))]
        private NetworkBool NetHubActive { get; set; }

        public FusionNetValue<float> SyncedTimeRemaining { get; private set; }
        public FusionNetValue<bool> SyncedHubActive { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;

        private GameObject _bannerObj;
        private Text _timerText;

        private void Awake()
        {
            if (matchManager == null) matchManager = GetComponent<NetworkMatchManager>() ?? FindFirstObjectByType<NetworkMatchManager>();
            EnsureWrappers();
            BuildTimerBanner();
            SetBannerVisible(false);
        }

        public override void Spawned()
        {
            if (matchManager == null) matchManager = GetComponent<NetworkMatchManager>() ?? FindFirstObjectByType<NetworkMatchManager>();
            EnsureWrappers();

            if (Object.HasStateAuthority)
            {
                NetTimeRemaining = 0f;
                NetHubActive = false;
            }

            SyncedTimeRemaining.SyncBaseline();
            SyncedHubActive.SyncBaseline();

            if (matchManager != null)
            {
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }

            SetBannerVisible(SyncedHubActive.Value);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (matchManager != null)
            {
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void EnsureWrappers()
        {
            if (SyncedTimeRemaining == null) SyncedTimeRemaining = new FusionNetValue<float>(() => IsSpawned ? NetTimeRemaining : 0f, 0f);
            if (SyncedHubActive == null) SyncedHubActive = new FusionNetValue<bool>(() => IsSpawned && (bool)NetHubActive, false);
        }

        private void Update()
        {
            if (!IsSpawned)
            {
                return;
            }

            if (IsServer && (bool)NetHubActive)
            {
                float next = Mathf.Max(0f, NetTimeRemaining - Time.deltaTime);
                NetTimeRemaining = next;

                if (next <= 0f)
                {
                    EndSafeShopAndStartDuel();
                }
            }

            if (_timerText != null && (bool)NetHubActive)
            {
                int totalSec = Mathf.CeilToInt(NetTimeRemaining);
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                _timerText.text = $"SAFE SHOP • DUEL IN  {mins}:{secs:00}   ([E] MERCHANT)";
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RequestEnterSafeShopHubServerRpc()
        {
            if (!IsServer)
            {
                return;
            }

            if (!(bool)NetHubActive && (matchManager == null || matchManager.CurrentPhase.Value == MatchPhase.Waves))
            {
                StartSafeShopHubServer();
            }
        }

        public void StartSafeShopHubServer()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            NetTimeRemaining = shopDurationSeconds;
            NetHubActive = true;
            HandleHubActiveRender();

            if (matchManager != null && matchManager.CurrentPhase.Value != MatchPhase.Shop)
            {
                matchManager.SetPhase(MatchPhase.Shop);
            }

            IReadOnlyList<NetworkKnightOwner> knights = NetworkKnightOwner.ActiveKnights;
            for (int i = 0; i < knights.Count; i++)
            {
                NetworkKnightOwner knight = knights[i];
                if (knight == null || !knight.IsSpawned)
                {
                    continue;
                }

                bool isPlayer1 = (bool)knight.IsFirstPlayer;
                Transform sp = isPlayer1 ? shopSpawnP1 : shopSpawnP2;
                Vector3 pos = sp != null ? sp.position : (isPlayer1 ? fallbackSpawnP1 : fallbackSpawnP2);
                Quaternion rot = sp != null ? sp.rotation : Quaternion.identity;

                RPC_EnterHubPlayer(knight.OwnerClientId, pos, rot);
            }
        }

        private void EndSafeShopAndStartDuel()
        {
            if (!IsServer) return;

            NetHubActive = false;
            HandleHubActiveRender();
            RPC_ExitHubAll();

            if (matchManager != null)
            {
                matchManager.SetPhase(MatchPhase.DuelCountdown);
            }
        }

        private void HandlePhaseChanged(MatchPhase nextPhase)
        {
            if (!IsServer) return;

            if (nextPhase == MatchPhase.Shop && !(bool)NetHubActive)
            {
                StartSafeShopHubServer();
            }
            else if (nextPhase == MatchPhase.DuelCountdown && (bool)NetHubActive)
            {
                NetHubActive = false;
                HandleHubActiveRender();
                RPC_ExitHubAll();
            }
        }

        private void HandleHubActiveRender()
        {
            SyncedHubActive?.NotifyIfChanged();
            SetBannerVisible(IsSpawned && (bool)NetHubActive);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_EnterHubPlayer(ulong targetClientId, Vector3 pos, Quaternion rot)
        {
            NetworkKnightOwner localKnight = NetworkKnightOwner.LocalKnight;
            if (localKnight == null || localKnight.OwnerClientId != targetClientId) return;

            GameObject localObj = localKnight.gameObject;
            if (localObj.TryGetComponent(out FirstPersonMotor motor)) motor.Teleport(pos, rot);
            else localObj.transform.SetPositionAndRotation(pos, rot);

            if (localObj.TryGetComponent(out NetworkTransform netTransform))
            {
                netTransform.Teleport(pos, rot);
            }

            if (localObj.TryGetComponent(out PlayerMatchProgress progress))
            {
                progress.SetReadyForPvP(false);
            }

            Enemies.WaveSpawner spawner = FindFirstObjectByType<Enemies.WaveSpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                spawner.StopInterWaveCountdown();
                spawner.ResetSpawner();
            }

            SetLocalCombatEnabled(localObj, false);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ExitHubAll()
        {
            ShopkeeperNpc[] npcs = FindObjectsByType<ShopkeeperNpc>(FindObjectsSortMode.None);
            for (int i = 0; i < npcs.Length; i++)
            {
                npcs[i].ForceCloseWithoutRelocking();
            }

            NetworkKnightOwner localKnight = NetworkKnightOwner.LocalKnight;
            if (localKnight != null)
            {
                SetLocalCombatEnabled(localKnight.gameObject, true);
                if (localKnight.TryGetComponent(out CursorController cursor))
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
