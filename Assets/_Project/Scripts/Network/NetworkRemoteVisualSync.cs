using System.Collections;
using Fusion;
using UnityEngine;

namespace MonsterKnight.Network
{
    public enum RemoteFlashType
    {
        Hit = 0,
        Blocked = 1,
        Parry = 2
    }

    /// <summary>
    /// Syncs lightweight visual feedback (hit flash, guard tint, golden parry flash) onto a knight's BodyVisual
    /// using URP-safe MaterialPropertyBlock and Fusion 2 RPCs.
    /// </summary>
    public class NetworkRemoteVisualSync : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("References")]
        [SerializeField] private NetworkPvPCombat pvpCombat;
        [SerializeField] private Renderer[] targetRenderers;

        [Header("Colors (Aligned with STYLE_BIBLE.md)")]
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color blockFlashColor = new Color(0.58f, 0.77f, 0.99f, 1f);
        [SerializeField] private Color parryFlashColor = new Color(1f, 0.722f, 0f, 1f);
        [SerializeField] private Color guardTintColor = new Color(0.75f, 0.85f, 0.98f, 1f);

        [Header("Durations (Seconds)")]
        [Min(0.02f)] [SerializeField] private float hitFlashDuration = 0.10f;
        [Min(0.02f)] [SerializeField] private float blockFlashDuration = 0.10f;
        [Min(0.02f)] [SerializeField] private float parryFlashDuration = 0.18f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private string lastFlashView = "None";
        [SerializeField] private bool isGuardTintActiveView;

        private MaterialPropertyBlock _propertyBlock;
        private Coroutine _flashRoutine;
        private int _lastBlockedFrame = -1;
        private bool _isGuarding;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            ResolveReferences();
        }

        public override void Spawned()
        {
            ResolveReferences();

            if (pvpCombat != null)
            {
                pvpCombat.SyncedIsBlocking.OnValueChanged -= HandleBlockingChanged;
                pvpCombat.SyncedIsBlocking.OnValueChanged += HandleBlockingChanged;
                _isGuarding = pvpCombat.SyncedIsBlocking.Value;
                ApplyIdleOrGuardTint();

                if (Object.HasStateAuthority)
                {
                    pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
                    pvpCombat.OnPvPHitConfirmed += HandleConfirmedHit;
                    pvpCombat.OnPvPBlockConfirmed -= HandleConfirmedBlock;
                    pvpCombat.OnPvPBlockConfirmed += HandleConfirmedBlock;
                    pvpCombat.OnPvPParryConfirmed -= HandleConfirmedParry;
                    pvpCombat.OnPvPParryConfirmed += HandleConfirmedParry;
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (pvpCombat != null)
            {
                pvpCombat.SyncedIsBlocking.OnValueChanged -= HandleBlockingChanged;
                pvpCombat.OnPvPHitConfirmed -= HandleConfirmedHit;
                pvpCombat.OnPvPBlockConfirmed -= HandleConfirmedBlock;
                pvpCombat.OnPvPParryConfirmed -= HandleConfirmedParry;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }

            ClearPropertyBlocks();
        }

        private void HandleBlockingChanged(bool previous, bool next)
        {
            _isGuarding = next;
            isGuardTintActiveView = next;

            if (_flashRoutine == null)
            {
                ApplyIdleOrGuardTint();
            }
        }

        private void HandleConfirmedHit(ulong attackerId, ulong victimId, float damage, Vector3 hitPoint)
        {
            if (_lastBlockedFrame == Time.frameCount)
            {
                return;
            }

            RPC_PlayVisualFlash(RemoteFlashType.Hit);
        }

        private void HandleConfirmedBlock(ulong attackerId, ulong victimId, float reducedDamage, Vector3 hitPoint)
        {
            _lastBlockedFrame = Time.frameCount;
            RPC_PlayVisualFlash(RemoteFlashType.Blocked);
        }

        private void HandleConfirmedParry(ulong attackerId, ulong victimId, Vector3 hitPoint)
        {
            RPC_PlayVisualFlash(RemoteFlashType.Parry);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayVisualFlash(RemoteFlashType flashType)
        {
            ResolveReferences();
            lastFlashView = flashType.ToString();

            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            Color color;
            float duration;

            switch (flashType)
            {
                case RemoteFlashType.Blocked:
                    color = blockFlashColor;
                    duration = blockFlashDuration;
                    break;

                case RemoteFlashType.Parry:
                    color = parryFlashColor;
                    duration = parryFlashDuration;
                    break;

                default:
                    color = hitFlashColor;
                    duration = hitFlashDuration;
                    break;
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
            }

            _flashRoutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            ApplyColor(color);
            yield return new WaitForSeconds(duration);
            _flashRoutine = null;
            ApplyIdleOrGuardTint();
        }

        private void ApplyIdleOrGuardTint()
        {
            isGuardTintActiveView = _isGuarding;

            if (_isGuarding)
            {
                ApplyColor(guardTintColor);
            }
            else
            {
                ClearPropertyBlocks();
            }
        }

        private void ApplyColor(Color color)
        {
            if (targetRenderers == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer r = targetRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(_propertyBlock);
                Material mat = r.sharedMaterial;

                if (mat != null && mat.HasProperty(BaseColorId))
                {
                    _propertyBlock.SetColor(BaseColorId, color);
                }
                else
                {
                    _propertyBlock.SetColor(ColorId, color);
                }

                r.SetPropertyBlock(_propertyBlock);
            }
        }

        private void ClearPropertyBlocks()
        {
            if (targetRenderers == null) return;
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                if (targetRenderers[i] != null)
                {
                    targetRenderers[i].SetPropertyBlock(null);
                }
            }
        }

        public void SetTargetRenderers(Renderer[] renderers)
        {
            ClearPropertyBlocks();
            targetRenderers = renderers;
            ApplyIdleOrGuardTint();
        }

        private void ResolveReferences()
        {
            if (pvpCombat == null) pvpCombat = GetComponent<NetworkPvPCombat>();

            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                Transform bodyVisual = transform.Find("BodyVisual");
                if (bodyVisual != null)
                {
                    targetRenderers = bodyVisual.GetComponentsInChildren<Renderer>(true);
                }
            }
        }

        [ContextMenu("Debug: Test Golden Parry Flash")]
        private void DebugTestParryFlash()
        {
            if (!Application.isPlaying) return;
            ResolveReferences();
            lastFlashView = "DebugParry";
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(parryFlashColor, parryFlashDuration));
        }

        [ContextMenu("Debug: Test Red Hit Flash")]
        private void DebugTestHitFlash()
        {
            if (!Application.isPlaying) return;
            ResolveReferences();
            lastFlashView = "DebugHit";
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(hitFlashColor, hitFlashDuration));
        }
    }
}
