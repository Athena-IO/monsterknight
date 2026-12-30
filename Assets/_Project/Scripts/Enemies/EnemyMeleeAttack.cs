using System;
using System.Collections;
using MonsterKnight.Combat;
using MonsterKnight.Core;
using UnityEngine;

namespace MonsterKnight.Enemies
{
    /// <summary>
    /// Handles 3-phase enemy melee attacks:
    /// 1. Telegraph (0.35s scale punch + visor lunge) so the player can dodge with Dash.
    /// 2. Impact (re-checks range and damages IDamageable using EnemyStats.attackDamage).
    /// 3. Recovery (restores visual pose and enforces EnemyStats.AttackInterval cooldown).
    /// </summary>
    [RequireComponent(typeof(EnemyUnit))]
    [RequireComponent(typeof(EnemyChaseAI))]
    public class EnemyMeleeAttack : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float telegraphDuration = 0.35f;
        [SerializeField, Min(0.01f)] private float recoveryDuration = 0.12f;
        [SerializeField, Min(0f)] private float rangeTolerance = 0.05f;

        [Header("Telegraph Visuals (Optional)")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform visorTransform;
        [SerializeField] private Vector3 telegraphScaleMultiplier = new Vector3(1.15f, 0.9f, 1.15f);
        [SerializeField] private Vector3 telegraphVisorOffset = new Vector3(0f, 0f, 0.16f);
        [SerializeField] private Color telegraphWarnColor = new Color(1f, 0.36f, 0.12f, 1f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private EnemyUnit _enemyUnit;
        private EnemyChaseAI _chaseAI;

        private Coroutine _attackCoroutine;
        private bool _isAttacking;
        private float _cooldownTimer;

        private Vector3 _defaultVisualScale = Vector3.one;
        private Vector3 _defaultVisorLocalPos = Vector3.zero;
        private Renderer[] _telegraphRenderers;
        private MaterialPropertyBlock _telegraphBlock;
        private bool _hasCachedDefaults;

        public bool IsAttacking => _isAttacking;
        public float CooldownRemaining => _cooldownTimer;

        public event Action OnTelegraphStarted;
        public event Action OnAttackExecuted;

        private void Awake()
        {
            _enemyUnit = GetComponent<EnemyUnit>();
            _chaseAI = GetComponent<EnemyChaseAI>();

            ResolveVisualReferences();
            CacheDefaultVisualPose();
        }

        private void OnDisable()
        {
            if (_attackCoroutine != null)
            {
                StopCoroutine(_attackCoroutine);
                _attackCoroutine = null;
            }

            _isAttacking = false;
            _cooldownTimer = 0f;
            ResetVisualPose();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            }

            if (!CanStartAttack())
            {
                return;
            }

            _attackCoroutine = StartCoroutine(AttackRoutine());
        }

        private bool CanStartAttack()
        {
            if (_enemyUnit == null || !_enemyUnit.IsAlive)
            {
                return false;
            }

            if (_isAttacking || _cooldownTimer > 0f)
            {
                return false;
            }

            if (_chaseAI == null || !_chaseAI.IsInAttackRange)
            {
                return false;
            }

            IDamageable targetDamageable = GetTargetDamageable(_chaseAI.Target);
            return targetDamageable != null && targetDamageable.IsAlive;
        }

        private IEnumerator AttackRoutine()
        {
            _isAttacking = true;
            OnTelegraphStarted?.Invoke();

            // Phase 1: Telegraph (gives the player a readable 0.35s window to Dash out)
            float elapsed = 0f;
            while (elapsed < telegraphDuration)
            {
                if (_enemyUnit == null || !_enemyUnit.IsAlive)
                {
                    AbortAttack();
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / telegraphDuration);
                ApplyTelegraphPose(t);
                yield return null;
            }

            if (_enemyUnit == null || !_enemyUnit.IsAlive)
            {
                AbortAttack();
                yield break;
            }

            // Phase 2: Impact (re-check distance after telegraph before dealing damage)
            EnemyStats stats = _enemyUnit.Stats;
            _cooldownTimer = stats != null ? stats.AttackInterval : 1f;
            TryApplyDamage();
            OnAttackExecuted?.Invoke();

            // Phase 3: Recovery
            float recoveryElapsed = 0f;
            while (recoveryElapsed < recoveryDuration)
            {
                if (_enemyUnit == null || !_enemyUnit.IsAlive)
                {
                    AbortAttack();
                    yield break;
                }

                recoveryElapsed += Time.deltaTime;
                float t = 1f - Mathf.Clamp01(recoveryElapsed / recoveryDuration);
                ApplyTelegraphPose(t);
                yield return null;
            }

            ResetVisualPose();
            _isAttacking = false;
            _attackCoroutine = null;
        }

        private void TryApplyDamage()
        {
            if (_chaseAI == null || _enemyUnit == null)
            {
                return;
            }

            Transform target = _chaseAI.Target;
            if (target == null)
            {
                return;
            }

            EnemyStats stats = _enemyUnit.Stats;
            float attackRange = stats != null ? stats.attackRange : 1.8f;
            float attackDamage = stats != null ? stats.attackDamage : 12f;

            if (!IsTargetWithinPlanarRange(target, attackRange + rangeTolerance))
            {
                return;
            }

            IDamageable damageable = GetTargetDamageable(target);
            if (damageable == null || !damageable.IsAlive)
            {
                return;
            }

            Vector3 hitPoint = target.position + Vector3.up * 0.9f;
            float finalDamage = attackDamage;

            PlayerBlockParry blockParry = target.GetComponent<PlayerBlockParry>() ?? target.GetComponentInParent<PlayerBlockParry>();
            if (blockParry != null)
            {
                finalDamage = blockParry.EvaluateIncomingDamage(attackDamage, out bool wasParried, out bool wasBlocked);
                if (wasParried)
                {
                    _cooldownTimer = Mathf.Max(_cooldownTimer, (stats != null ? stats.AttackInterval : 1f) + blockParry.StaggerDuration);
                    FloatingTextPopup.Spawn("PARRY!", hitPoint + Vector3.up * 0.45f, new Color(1f, 0.85f, 0.15f, 1f), 1.35f);
                    return;
                }

                if (wasBlocked)
                {
                    FloatingTextPopup.Spawn("BLOCKED", hitPoint + Vector3.up * 0.4f, new Color(0.58f, 0.82f, 1f, 1f), 1.1f);
                }
            }

            if (finalDamage > 0f)
            {
                damageable.TakeDamage(finalDamage, hitPoint);
            }
        }

        private bool IsTargetWithinPlanarRange(Transform target, float maxRange)
        {
            Vector3 selfPos = transform.position;
            Vector3 targetPos = target.position;
            if (Mathf.Abs(targetPos.y - selfPos.y) > 2.4f)
            {
                return false;
            }

            selfPos.y = 0f;
            targetPos.y = 0f;

            return Vector3.SqrMagnitude(targetPos - selfPos) <= maxRange * maxRange;
        }

        private static IDamageable GetTargetDamageable(Transform target)
        {
            if (target == null)
            {
                return null;
            }

            return target.GetComponent<IDamageable>() ?? target.GetComponentInParent<IDamageable>();
        }

        private void ResolveVisualReferences()
        {
            if (visualRoot == null)
            {
                Transform foundVisual = transform.Find("Visual");
                visualRoot = foundVisual != null ? foundVisual : transform;
            }

            if (visorTransform == null)
            {
                visorTransform = transform.Find("Visor");
            }
        }

        private void CacheDefaultVisualPose()
        {
            if (_hasCachedDefaults)
            {
                return;
            }

            if (visualRoot != null)
            {
                _defaultVisualScale = visualRoot.localScale;
            }

            if (visorTransform != null)
            {
                _defaultVisorLocalPos = visorTransform.localPosition;
            }

            if (visualRoot != null)
            {
                _telegraphRenderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            }

            _telegraphBlock = new MaterialPropertyBlock();
            _hasCachedDefaults = true;
        }

        private void ApplyTelegraphPose(float progress)
        {
            if (visualRoot != null)
            {
                Vector3 targetScale = Vector3.Scale(_defaultVisualScale, telegraphScaleMultiplier);
                visualRoot.localScale = Vector3.Lerp(_defaultVisualScale, targetScale, progress);
            }

            if (visorTransform != null)
            {
                visorTransform.localPosition = Vector3.Lerp(
                    _defaultVisorLocalPos,
                    _defaultVisorLocalPos + telegraphVisorOffset,
                    progress);
            }

            ApplyTelegraphTint(progress);
        }

        private void ResetVisualPose()
        {
            if (!_hasCachedDefaults)
            {
                return;
            }

            if (visualRoot != null)
            {
                visualRoot.localScale = _defaultVisualScale;
            }

            if (visorTransform != null)
            {
                visorTransform.localPosition = _defaultVisorLocalPos;
            }

            ClearTelegraphTint();
        }

        private void ApplyTelegraphTint(float progress)
        {
            if (_telegraphRenderers == null || _telegraphBlock == null || progress <= 0.001f)
            {
                return;
            }

            Color tint = Color.Lerp(Color.white, telegraphWarnColor, Mathf.Clamp01(progress * 1.25f));
            for (int i = 0; i < _telegraphRenderers.Length; i++)
            {
                Renderer r = _telegraphRenderers[i];
                if (r == null)
                    continue;

                r.GetPropertyBlock(_telegraphBlock);
                Material mat = r.sharedMaterial;
                if (mat != null && mat.HasProperty(BaseColorId))
                    _telegraphBlock.SetColor(BaseColorId, tint);
                else
                    _telegraphBlock.SetColor(ColorId, tint);
                r.SetPropertyBlock(_telegraphBlock);
            }
        }

        private void ClearTelegraphTint()
        {
            if (_telegraphRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _telegraphRenderers.Length; i++)
            {
                if (_telegraphRenderers[i] != null)
                    _telegraphRenderers[i].SetPropertyBlock(null);
            }
        }

        private void AbortAttack()
        {
            ResetVisualPose();
            _isAttacking = false;
            _attackCoroutine = null;
        }
    }
}
