using System.Collections;
using MonsterKnight.Combat;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Controls an immortal practice dummy (instance of TrainingDummy.prefab) placed inside Arena_A / Arena_B.
    /// Put this script on an active parent slot object so toggling dummyRoot never disables this controller.
    /// Visible ONLY during MatchPhase.WaitingForOpponent; resets HP and position after knockdown.
    /// </summary>
    public class WaitingRoomDummy : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Child TrainingDummy instance to show/hide without disabling this parent slot.")]
        [SerializeField] private GameObject dummyRoot;
        [SerializeField] private HealthComponent dummyHealth;

        [Header("Warmup Settings")]
        [Min(0.1f)]
        [SerializeField] private float respawnDelay = 1f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private bool isDummyActiveView;
        [SerializeField] private int timesResetView;

        private NetworkMatchManager _subscribedManager;
        private Vector3 _initialLocalPosition;
        private Quaternion _initialLocalRotation;
        private bool _capturedPose;
        private Coroutine _refillRoutine;

        private void Awake()
        {
            ResolveReferences();
            CaptureInitialPose();
            SetDummyVisible(false);
        }

        private void OnEnable()
        {
            ResolveReferences();

            if (dummyHealth != null)
            {
                dummyHealth.OnDied += HandleDummyDied;
            }

            TrySubscribeMatchManager();
        }

        private void OnDisable()
        {
            if (dummyHealth != null)
            {
                dummyHealth.OnDied -= HandleDummyDied;
            }

            UnsubscribeMatchManager();
            StopRefillRoutine();
        }

        private void Update()
        {
            if (_subscribedManager == null)
            {
                TrySubscribeMatchManager();
            }
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            bool shouldShow = phase == MatchPhase.WaitingForOpponent;
            SetDummyVisible(shouldShow);
        }

        private void SetDummyVisible(bool visible)
        {
            StopRefillRoutine();

            if (dummyRoot == null)
            {
                isDummyActiveView = false;
                return;
            }

            if (visible)
            {
                RestoreInitialPose();
                dummyRoot.SetActive(true);
                if (dummyHealth != null)
                {
                    dummyHealth.ResetHealth();
                }
            }
            else
            {
                dummyRoot.SetActive(false);
            }

            isDummyActiveView = visible;
        }

        private void HandleDummyDied()
        {
            if (dummyRoot == null || !dummyRoot.activeInHierarchy)
            {
                return;
            }

            StopRefillRoutine();
            _refillRoutine = StartCoroutine(RefillAfterDelayRoutine());
        }

        private IEnumerator RefillAfterDelayRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);

            if (dummyRoot != null && dummyRoot.activeInHierarchy)
            {
                RestoreInitialPose();
                if (dummyHealth != null)
                {
                    dummyHealth.ResetHealth();
                }

                timesResetView++;
            }

            _refillRoutine = null;
        }

        private void CaptureInitialPose()
        {
            if (dummyRoot != null && !_capturedPose)
            {
                _initialLocalPosition = dummyRoot.transform.localPosition;
                _initialLocalRotation = dummyRoot.transform.localRotation;
                _capturedPose = true;
            }
        }

        private void RestoreInitialPose()
        {
            if (dummyRoot != null && _capturedPose)
            {
                dummyRoot.transform.localPosition = _initialLocalPosition;
                dummyRoot.transform.localRotation = _initialLocalRotation;
            }
        }

        private void TrySubscribeMatchManager()
        {
            NetworkMatchManager manager = NetworkMatchManager.Instance;
            if (manager == null || _subscribedManager == manager)
            {
                return;
            }

            UnsubscribeMatchManager();
            _subscribedManager = manager;
            _subscribedManager.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(_subscribedManager.CurrentPhase.Value);
        }

        private void UnsubscribeMatchManager()
        {
            if (_subscribedManager != null)
            {
                _subscribedManager.OnPhaseChanged -= HandlePhaseChanged;
                _subscribedManager = null;
            }
        }

        private void StopRefillRoutine()
        {
            if (_refillRoutine != null)
            {
                StopCoroutine(_refillRoutine);
                _refillRoutine = null;
            }
        }

        private void ResolveReferences()
        {
            if (dummyRoot == null && transform.childCount > 0)
            {
                dummyRoot = transform.GetChild(0).gameObject;
            }

            if (dummyHealth == null && dummyRoot != null)
            {
                dummyHealth = dummyRoot.GetComponentInChildren<HealthComponent>(true);
            }
        }

        [ContextMenu("Debug: Show Dummy (WaitingForOpponent)")]
        private void DebugShowDummy()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            ResolveReferences();
            CaptureInitialPose();
            SetDummyVisible(true);
        }

        [ContextMenu("Debug: Hide Dummy")]
        private void DebugHideDummy()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            SetDummyVisible(false);
        }
    }
}
