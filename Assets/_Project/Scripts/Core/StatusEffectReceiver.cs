using System;
using UnityEngine;

namespace MonsterKnight.Core
{
    /// <summary>
    /// Tracks active on-hit status effects (Burn DOT, Slow move-speed reduction) on Players, NPCs, or Dummies.
    /// Refresh-only (no infinite stacking), NGO-free, and drives MaterialPropertyBlock visual tinting.
    /// </summary>
    public class StatusEffectReceiver : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color BurnTint = new Color(1f, 0.3529f, 0.1216f, 1f);
        private static readonly Color SlowTint = new Color(0.2f, 0.8392f, 1f, 1f);

        [Header("Default Status Spec Values (Used if ApplyBurn/ApplySlow called without Spec)")]
        [SerializeField, Min(0.1f)] private float defaultBurnDuration = 2.0f;
        [SerializeField, Min(0.1f)] private float defaultBurnTickInterval = 0.5f;
        [SerializeField, Min(0.1f)] private float defaultBurnDamagePerTick = 2.0f;
        [SerializeField, Min(0.1f)] private float defaultSlowDuration = 2.0f;
        [SerializeField, Range(0.1f, 1f)] private float defaultSlowMultiplier = 0.70f;

        [Header("Visual Feedback")]
        [SerializeField] private bool tintRenderersOnStatus = true;

        public event Action<SpecialAbilityType, float> OnStatusStarted;
        public event Action<SpecialAbilityType, float> OnStatusUpdated;
        public event Action<SpecialAbilityType> OnStatusEnded;

        public bool IsBurning => _burnRemaining > 0f;
        public bool IsSlowed => _slowRemaining > 0f;
        public float BurnRemaining => Mathf.Max(0f, _burnRemaining);
        public float SlowRemaining => Mathf.Max(0f, _slowRemaining);
        public float MoveSpeedMultiplier => IsSlowed ? _activeSlowMultiplier : 1f;

        private IDamageable _damageable;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private float _burnRemaining;
        private float _burnTickInterval = 0.5f;
        private float _burnDamagePerTick = 2f;
        private float _burnTickTimer;

        private float _slowRemaining;
        private float _activeSlowMultiplier = 1f;
        private bool _hasActiveTint;

        private void Awake()
        {
            _damageable = GetComponent<IDamageable>() ?? GetComponentInParent<IDamageable>();
            if (tintRenderersOnStatus)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
                _mpb = new MaterialPropertyBlock();
            }
        }

        private void OnDisable()
        {
            ClearAllStatuses();
        }

        private void Update()
        {
            if (_damageable != null && !_damageable.IsAlive)
            {
                ClearAllStatuses();
                return;
            }

            float dt = Time.deltaTime;
            bool tintNeedsUpdate = false;

            if (_burnRemaining > 0f)
            {
                _burnRemaining -= dt;
                _burnTickTimer += dt;

                while (_burnTickTimer >= _burnTickInterval && _burnRemaining > -_burnTickInterval * 0.5f)
                {
                    _burnTickTimer -= _burnTickInterval;
                    ApplyBurnTick();
                    if (_damageable != null && !_damageable.IsAlive)
                    {
                        ClearAllStatuses();
                        return;
                    }
                }

                if (_burnRemaining <= 0f)
                {
                    _burnRemaining = 0f;
                    _burnTickTimer = 0f;
                    OnStatusEnded?.Invoke(SpecialAbilityType.Burn);
                    tintNeedsUpdate = true;
                }
                else
                {
                    OnStatusUpdated?.Invoke(SpecialAbilityType.Burn, _burnRemaining);
                    tintNeedsUpdate = true;
                }
            }

            if (_slowRemaining > 0f)
            {
                _slowRemaining -= dt;
                if (_slowRemaining <= 0f)
                {
                    _slowRemaining = 0f;
                    _activeSlowMultiplier = 1f;
                    OnStatusEnded?.Invoke(SpecialAbilityType.Slow);
                    tintNeedsUpdate = true;
                }
                else
                {
                    OnStatusUpdated?.Invoke(SpecialAbilityType.Slow, _slowRemaining);
                    tintNeedsUpdate = true;
                }
            }

            if (tintNeedsUpdate)
            {
                RefreshVisualTint();
            }
        }

        /// <summary>
        /// Applies the status effect defined by <paramref name="spec"/> (Burn or Slow).
        /// </summary>
        public void ApplyAbility(SpecialAbilitySpec spec)
        {
            if (spec == null)
            {
                return;
            }

            switch (spec.abilityType)
            {
                case SpecialAbilityType.Burn:
                    ApplyBurn(spec.duration, spec.tickInterval, spec.damagePerTick);
                    break;

                case SpecialAbilityType.Slow:
                    ApplySlow(spec.duration, spec.moveSpeedMultiplier);
                    break;
            }
        }

        /// <summary>
        /// Starts or refreshes Burn DOT without infinite stacking.
        /// </summary>
        public void ApplyBurn(float duration = -1f, float tickInterval = -1f, float damagePerTick = -1f)
        {
            if (_damageable != null && !_damageable.IsAlive)
            {
                return;
            }

            float safeDuration = duration > 0f ? duration : defaultBurnDuration;
            _burnTickInterval = tickInterval > 0f ? tickInterval : defaultBurnTickInterval;
            _burnDamagePerTick = damagePerTick > 0f ? damagePerTick : defaultBurnDamagePerTick;

            bool wasBurning = _burnRemaining > 0f;
            _burnRemaining = safeDuration;

            if (!wasBurning)
            {
                _burnTickTimer = 0f;
                OnStatusStarted?.Invoke(SpecialAbilityType.Burn, _burnRemaining);
            }
            else
            {
                // Refresh duration only (no stack multiplier or double-tick burst).
                OnStatusUpdated?.Invoke(SpecialAbilityType.Burn, _burnRemaining);
            }

            RefreshVisualTint();
        }

        /// <summary>
        /// Starts or refreshes Slow movement reduction without stacking multipliers.
        /// </summary>
        public void ApplySlow(float duration = -1f, float speedMultiplier = -1f)
        {
            if (_damageable != null && !_damageable.IsAlive)
            {
                return;
            }

            float safeDuration = duration > 0f ? duration : defaultSlowDuration;
            _activeSlowMultiplier = speedMultiplier > 0f ? Mathf.Clamp(speedMultiplier, 0.1f, 1f) : defaultSlowMultiplier;

            bool wasSlowed = _slowRemaining > 0f;
            _slowRemaining = safeDuration;

            if (!wasSlowed)
            {
                OnStatusStarted?.Invoke(SpecialAbilityType.Slow, _slowRemaining);
            }
            else
            {
                OnStatusUpdated?.Invoke(SpecialAbilityType.Slow, _slowRemaining);
            }

            RefreshVisualTint();
        }

        /// <summary>
        /// Immediately clears all active debuffs and restores renderer visuals (used on death / Rematch).
        /// </summary>
        public void ClearAllStatuses()
        {
            bool wasBurning = _burnRemaining > 0f;
            bool wasSlowed = _slowRemaining > 0f;

            _burnRemaining = 0f;
            _burnTickTimer = 0f;
            _slowRemaining = 0f;
            _activeSlowMultiplier = 1f;

            if (wasBurning)
            {
                OnStatusEnded?.Invoke(SpecialAbilityType.Burn);
            }

            if (wasSlowed)
            {
                OnStatusEnded?.Invoke(SpecialAbilityType.Slow);
            }

            RefreshVisualTint();
        }

        private void ApplyBurnTick()
        {
            if (_damageable == null || !_damageable.IsAlive)
            {
                return;
            }

            Vector3 hitPoint = transform.position + Vector3.up * 1.1f;
            _damageable.TakeDamage(_burnDamagePerTick, hitPoint);
        }

        private void RefreshVisualTint()
        {
            if (!tintRenderersOnStatus || _renderers == null || _renderers.Length == 0 || _mpb == null)
            {
                return;
            }

            bool hasStatus = IsBurning || IsSlowed;
            if (!hasStatus)
            {
                if (_hasActiveTint)
                {
                    for (int i = 0; i < _renderers.Length; i++)
                    {
                        if (_renderers[i] != null)
                        {
                            _renderers[i].SetPropertyBlock(null);
                        }
                    }

                    _hasActiveTint = false;
                }

                return;
            }

            Color targetTint;
            if (IsBurning && IsSlowed)
            {
                targetTint = Color.Lerp(BurnTint, SlowTint, 0.5f);
            }
            else if (IsBurning)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 16f);
                targetTint = Color.Lerp(Color.white, BurnTint, pulse * 0.75f);
            }
            else
            {
                targetTint = Color.Lerp(Color.white, SlowTint, 0.65f);
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, targetTint);
                _mpb.SetColor(ColorId, targetTint);
                _mpb.SetColor(EmissionColorId, targetTint * 0.35f);
                r.SetPropertyBlock(_mpb);
            }

            _hasActiveTint = true;
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Apply Burn (2s = 8 DMG)")]
        private void DebugApplyBurn()
        {
            ApplyBurn();
            Debug.Log($"[StatusEffectReceiver] Applied Burn ({defaultBurnDamagePerTick} DMG / {defaultBurnTickInterval}s for {defaultBurnDuration}s) on {name}", this);
        }

        [ContextMenu("Test/Apply Slow (-30% Speed, 2s)")]
        private void DebugApplySlow()
        {
            ApplySlow();
            Debug.Log($"[StatusEffectReceiver] Applied Slow ({defaultSlowMultiplier:0.00}x speed for {defaultSlowDuration}s) on {name}", this);
        }

        [ContextMenu("Test/Apply Fatal Burn (Continuous 20s)")]
        private void DebugApplyFatalBurn()
        {
            ApplyBurn(20f, defaultBurnTickInterval, defaultBurnDamagePerTick);
            Debug.Log($"[StatusEffectReceiver] Applied Fatal Burn (20s DOT) on {name}", this);
        }

        [ContextMenu("Test/Clear All Statuses")]
        private void DebugClearStatuses() => ClearAllStatuses();

        [UnityEditor.MenuItem("MonsterKnight/Phase 5/Test: Burn First Live NPC (Kills with 2 DMG Ticks)")]
        private static void MenuBurnFirstLiveNpc()
        {
            StatusEffectReceiver target = FindFirstLiveNpcReceiver();
            if (target == null)
            {
                Debug.LogWarning("[StatusEffectReceiver] Enter Play Mode with an active NPC to test Burn.");
                return;
            }

            target.ApplyBurn(20f, target.defaultBurnTickInterval, target.defaultBurnDamagePerTick);
            Debug.Log($"[StatusEffectReceiver] Applied Fatal Burn DOT (2 DMG every 0.5s) to '{target.name}'.", target);
        }

        [UnityEditor.MenuItem("MonsterKnight/Phase 5/Test: Slow First Live NPC (-30% Speed for 4s)")]
        private static void MenuSlowFirstLiveNpc()
        {
            StatusEffectReceiver target = FindFirstLiveNpcReceiver();
            if (target == null)
            {
                Debug.LogWarning("[StatusEffectReceiver] Enter Play Mode with an active NPC to test Slow.");
                return;
            }

            target.ApplySlow(4.0f, target.defaultSlowMultiplier);
            Debug.Log($"[StatusEffectReceiver] Applied Slow ({target.MoveSpeedMultiplier:0.00}x speed for 4s) to '{target.name}'.", target);
        }

        private static StatusEffectReceiver FindFirstLiveNpcReceiver()
        {
            StatusEffectReceiver[] all = FindObjectsByType<StatusEffectReceiver>(FindObjectsSortMode.None);
            foreach (StatusEffectReceiver r in all)
            {
                if (r != null && r.gameObject.layer == 6 && r.gameObject.name.StartsWith("NPC_"))
                {
                    IDamageable dmg = r.GetComponent<IDamageable>();
                    if (dmg != null && dmg.IsAlive)
                    {
                        return r;
                    }
                }
            }

            return null;
        }
#endif
    }
}
