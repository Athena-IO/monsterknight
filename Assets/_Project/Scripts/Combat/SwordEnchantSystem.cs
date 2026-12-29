using System;
using System.Collections;
using MonsterKnight.Core;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Manages the active Sword Enchant applied onto the knight's blade:
    /// - Fire (Burn DOT: 2 dmg / 0.5s for 2s, CD 6s)
    /// - Slow (-35% Move Speed for 1s, Dash REMAINS usable!, CD 5s)
    /// - Lightning (Delayed strike: 20 dmg after 2.0s, CD 10s)
    /// - Lifesteal (Heals 20% of unblocked damage, CD 4s)
    /// - Bleed (3 dmg / 1s for 3s, CD 7s)
    /// - GuardBreaker (Reduces enemy Block mitigation on next guarded hit, ignored by Parry, CD 8s)
    ///
    /// Includes internal per-effect cooldown (anti-One-Shot protection!), live HUD cooldown events,
    /// blade MaterialPropertyBlock color tint, and optional external VFX prefab slots.
    /// </summary>
    public class SwordEnchantSystem : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Data & Active Enchant")]
        [SerializeField] private SwordSkillSpec spec;
        [SerializeField] private SwordEnchantType activeEnchant = SwordEnchantType.None;

        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private HealthComponent ownerHealth;
        [SerializeField] private FirstPersonMotor ownerMotor;
        [SerializeField] private PlayerBlockParry ownerBlockParry;
        [Tooltip("Optional blade renderers tinted with the active enchant color (auto-found if empty).")]
        [SerializeField] private Renderer[] bladeRenderers;

        [Header("Optional External VFX Prefabs (Drop In Any VFX Later!)")]
        [SerializeField] private GameObject fireVfxPrefab;
        [SerializeField] private GameObject slowVfxPrefab;
        [SerializeField] private GameObject lightningMarkVfxPrefab;
        [SerializeField] private GameObject lightningBoltVfxPrefab;
        [SerializeField] private GameObject lifestealVfxPrefab;
        [SerializeField] private GameObject bleedVfxPrefab;
        [Min(0.5f)] [SerializeField] private float vfxLifetime = 2.2f;

        [Header("Debug Snapshot (Read-Only)")]
        [SerializeField] private float cooldownRemainingView;
        [SerializeField] private float cooldownMaxView;
        [SerializeField] private string activeDebuffsView = "None";

        private float _cooldownRemaining;
        private float _cooldownMax;
        private MaterialPropertyBlock _bladeBlock;
        private Coroutine _fireRoutine;
        private Coroutine _bleedRoutine;
        private Coroutine _slowRoutine;

        public SwordEnchantType ActiveEnchant => activeEnchant;
        public float CooldownRemaining => _cooldownRemaining;
        public float CooldownMax => _cooldownMax;
        public bool IsEnchantReady => activeEnchant != SwordEnchantType.None && _cooldownRemaining <= 0.001f;

        /// <summary>Fired when the active Sword Enchant changes (used by HUD & NetworkSkillSync).</summary>
        public event Action<SwordEnchantType> OnEnchantChanged;
        /// <summary>Fired as the active Enchant's cooldown ticks down (used by SkillCooldownHud).</summary>
        public event Action<SwordEnchantType, float, float> OnEnchantCooldownUpdated;
        /// <summary>Fired when an Enchant procs on a hit target (used by NetworkSkillSync in PvP).</summary>
        public event Action<IDamageable, Vector3, SwordEnchantType> OnEnchantTriggeredOnTarget;

        private void Awake()
        {
            _bladeBlock = new MaterialPropertyBlock();
            ResolveReferences();
            ApplyBladeTint();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget += HandleMeleeHit;
            }

            if (swordSkills != null)
            {
                swordSkills.OnSkillHitTarget += HandleSkillHit;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnHitTarget -= HandleMeleeHit;
            }

            if (swordSkills != null)
            {
                swordSkills.OnSkillHitTarget -= HandleSkillHit;
            }
        }

        private void Update()
        {
            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);
                cooldownRemainingView = _cooldownRemaining;
                OnEnchantCooldownUpdated?.Invoke(activeEnchant, _cooldownRemaining, _cooldownMax);
            }
        }

        /// <summary>
        /// Equips or replaces the knight's active Sword Enchant (from Shop or Draft).
        /// </summary>
        public void SetActiveEnchant(SwordEnchantType newEnchant)
        {
            activeEnchant = newEnchant;
            _cooldownRemaining = 0f;
            _cooldownMax = GetCooldownForEnchant(newEnchant);
            cooldownRemainingView = 0f;
            cooldownMaxView = _cooldownMax;

            ApplyBladeTint();
            OnEnchantChanged?.Invoke(activeEnchant);
            OnEnchantCooldownUpdated?.Invoke(activeEnchant, 0f, _cooldownMax);
        }

        /// <summary>
        /// Resets enchant and clears all active DOT/Slow debuffs (used on Rematch).
        /// </summary>
        public void ResetAll(bool clearEnchant = true)
        {
            ClearIncomingDebuffs();
            _cooldownRemaining = 0f;
            cooldownRemainingView = 0f;

            if (clearEnchant)
            {
                SetActiveEnchant(SwordEnchantType.None);
            }
            else
            {
                OnEnchantCooldownUpdated?.Invoke(activeEnchant, 0f, _cooldownMax);
            }
        }

        /// <summary>
        /// Clears active Fire / Bleed / Slow effects running on this knight.
        /// </summary>
        public void ClearIncomingDebuffs()
        {
            if (_fireRoutine != null) { StopCoroutine(_fireRoutine); _fireRoutine = null; }
            if (_bleedRoutine != null) { StopCoroutine(_bleedRoutine); _bleedRoutine = null; }
            if (_slowRoutine != null) { StopCoroutine(_slowRoutine); _slowRoutine = null; }
            if (ownerMotor != null) ownerMotor.SetSpeedMultiplier(1f);
            activeDebuffsView = "None";
        }

        /// <summary>
        /// Returns true and consumes GuardBreaker cooldown if GuardBreaker is active and ready.
        /// Caller must ensure target is NOT parrying (Parry always beats GuardBreaker!).
        /// </summary>
        public bool TryConsumeGuardBreaker(out float overrideBlockMultiplier)
        {
            overrideBlockMultiplier = spec != null ? spec.guardBreakerBlockDamageMultiplier : 0.55f;
            if (activeEnchant != SwordEnchantType.GuardBreaker || !IsEnchantReady)
            {
                return false;
            }

            StartCooldown(SwordEnchantType.GuardBreaker);
            return true;
        }

        /// <summary>
        /// Applies an incoming enchant effect onto this target (called locally for NPCs or from server RPC in PvP).
        /// </summary>
        public void ApplyIncomingEnchant(SwordEnchantType type, Vector3 hitPoint)
        {
            switch (type)
            {
                case SwordEnchantType.Fire:
                    if (_fireRoutine != null) StopCoroutine(_fireRoutine);
                    _fireRoutine = StartCoroutine(DotRoutine(
                        "Fire",
                        spec != null ? spec.fireDuration : 2.0f,
                        spec != null ? spec.fireTickInterval : 0.5f,
                        spec != null ? spec.fireDamagePerTick : 2.0f,
                        () => _fireRoutine = null));
                    SpawnOptionalVfx(fireVfxPrefab, transform.position + Vector3.up * 1.0f);
                    break;

                case SwordEnchantType.Bleed:
                    if (_bleedRoutine != null) StopCoroutine(_bleedRoutine);
                    _bleedRoutine = StartCoroutine(DotRoutine(
                        "Bleed",
                        spec != null ? spec.bleedDuration : 3.0f,
                        spec != null ? spec.bleedTickInterval : 1.0f,
                        spec != null ? spec.bleedDamagePerTick : 3.0f,
                        () => _bleedRoutine = null));
                    SpawnOptionalVfx(bleedVfxPrefab, hitPoint);
                    break;

                case SwordEnchantType.Slow:
                    if (_slowRoutine != null) StopCoroutine(_slowRoutine);
                    _slowRoutine = StartCoroutine(SlowRoutine(
                        spec != null ? spec.slowDuration : 1.0f,
                        spec != null ? spec.slowSpeedMultiplier : 0.65f));
                    SpawnOptionalVfx(slowVfxPrefab, transform.position + Vector3.up * 0.2f);
                    break;

                case SwordEnchantType.Lightning:
                    StartCoroutine(DelayedLightningRoutine(
                        spec != null ? spec.lightningDelay : 2.0f,
                        spec != null ? spec.lightningDamage : 20.0f));
                    break;
            }
        }

        public float GetCooldownForEnchant(SwordEnchantType type)
        {
            return type switch
            {
                SwordEnchantType.Fire => spec != null ? spec.fireCooldown : 6.0f,
                SwordEnchantType.Slow => spec != null ? spec.slowCooldown : 5.0f,
                SwordEnchantType.Lightning => spec != null ? spec.lightningCooldown : 10.0f,
                SwordEnchantType.Lifesteal => spec != null ? spec.lifestealCooldown : 4.0f,
                SwordEnchantType.Bleed => spec != null ? spec.bleedCooldown : 7.0f,
                SwordEnchantType.GuardBreaker => spec != null ? spec.guardBreakerCooldown : 8.0f,
                _ => 0f
            };
        }

        public static Color GetEnchantColor(SwordEnchantType type)
        {
            return type switch
            {
                SwordEnchantType.Fire => new Color(1f, 0.35f, 0.12f, 1f),       // #FF5A1F
                SwordEnchantType.Slow => new Color(0.2f, 0.84f, 1f, 1f),        // #33D6FF
                SwordEnchantType.Lightning => new Color(1f, 0.9f, 0.3f, 1f),    // #FFE64D
                SwordEnchantType.Lifesteal => new Color(0f, 1f, 0.53f, 1f),     // #00FF88
                SwordEnchantType.Bleed => new Color(0.8f, 0.12f, 0.24f, 1f),    // #CC1F3D
                SwordEnchantType.GuardBreaker => new Color(0.62f, 0.31f, 0.87f, 1f), // #9D4EDD
                _ => Color.white
            };
        }

        private void HandleMeleeHit(IDamageable target, Vector3 hitPoint)
        {
            float baseDmg = meleeAttack != null ? 18f * meleeAttack.LastDamageMultiplier : 18f;
            TryProcEnchant(target, hitPoint, baseDmg);
        }

        private void HandleSkillHit(IDamageable target, Vector3 hitPoint, float damage, float knockback, SwordSkillId skillId)
        {
            TryProcEnchant(target, hitPoint, damage);
        }

        private void TryProcEnchant(IDamageable target, Vector3 hitPoint, float hitDamage)
        {
            if (target == null || !IsEnchantReady)
            {
                return;
            }

            bool isLocalAllowed = meleeAttack == null || meleeAttack.ShouldApplyLocalDamage == null || meleeAttack.ShouldApplyLocalDamage(target);
            SwordEnchantType triggered = activeEnchant;

            if (triggered == SwordEnchantType.GuardBreaker)
            {
                // GuardBreaker is checked directly against blocking defenders in PvP combat.
                return;
            }

            StartCooldown(triggered);

            if (triggered == SwordEnchantType.Lifesteal)
            {
                if (isLocalAllowed && ownerHealth != null)
                {
                    float heal = hitDamage * (spec != null ? spec.lifestealFraction : 0.20f);
                    ownerHealth.Heal(heal);
                    SpawnOptionalVfx(lifestealVfxPrefab, transform.position + Vector3.up * 1.0f);
                }
            }
            else if (isLocalAllowed)
            {
                ApplyToLocalTarget(target, hitPoint, triggered);
            }

            OnEnchantTriggeredOnTarget?.Invoke(target, hitPoint, triggered);
        }

        private void ApplyToLocalTarget(IDamageable target, Vector3 hitPoint, SwordEnchantType type)
        {
            if (target is Component comp && comp.TryGetComponent(out SwordEnchantSystem targetSystem))
            {
                targetSystem.ApplyIncomingEnchant(type, hitPoint);
                return;
            }

            // Fallback for plain NPCs without SwordEnchantSystem attached
            switch (type)
            {
                case SwordEnchantType.Fire:
                    StartCoroutine(ExternalDotRoutine(target,
                        spec != null ? spec.fireDuration : 2.0f,
                        spec != null ? spec.fireTickInterval : 0.5f,
                        spec != null ? spec.fireDamagePerTick : 2.0f));
                    SpawnOptionalVfx(fireVfxPrefab, hitPoint);
                    break;

                case SwordEnchantType.Bleed:
                    StartCoroutine(ExternalDotRoutine(target,
                        spec != null ? spec.bleedDuration : 3.0f,
                        spec != null ? spec.bleedTickInterval : 1.0f,
                        spec != null ? spec.bleedDamagePerTick : 3.0f));
                    SpawnOptionalVfx(bleedVfxPrefab, hitPoint);
                    break;

                case SwordEnchantType.Lightning:
                    StartCoroutine(ExternalDelayedLightningRoutine(target, hitPoint,
                        spec != null ? spec.lightningDelay : 2.0f,
                        spec != null ? spec.lightningDamage : 20.0f));
                    break;
            }
        }

        private IEnumerator DotRoutine(string label, float duration, float interval, float dmgPerTick, Action onDone)
        {
            activeDebuffsView = label;
            float elapsed = 0f;
            float tick = Mathf.Max(0.15f, interval);
            while (elapsed < duration)
            {
                yield return new WaitForSeconds(tick);
                elapsed += tick;
                if (ownerHealth != null)
                {
                    ownerHealth.TakeDamage(dmgPerTick, transform.position + Vector3.up * 1.0f);
                }
            }
            activeDebuffsView = "None";
            onDone?.Invoke();
        }

        private IEnumerator SlowRoutine(float duration, float speedMultiplier)
        {
            activeDebuffsView = "Slow";
            // Only affects walking speed — PlayerDash remains 100% usable for counterplay!
            if (ownerMotor != null)
            {
                ownerMotor.SetSpeedMultiplier(speedMultiplier);
            }

            yield return new WaitForSeconds(duration);

            if (ownerMotor != null)
            {
                ownerMotor.SetSpeedMultiplier(1f);
            }

            activeDebuffsView = "None";
            _slowRoutine = null;
        }

        private IEnumerator DelayedLightningRoutine(float delay, float dmg)
        {
            SpawnOptionalVfx(lightningMarkVfxPrefab, transform.position + Vector3.up * 1.8f);
            yield return new WaitForSeconds(delay);
            SpawnOptionalVfx(lightningBoltVfxPrefab, transform.position + Vector3.up * 1.0f);

            if (ownerHealth != null)
            {
                float finalDmg = dmg;
                if (ownerBlockParry != null && ownerBlockParry.IsBlocking)
                {
                    finalDmg *= 0.25f; // Lightning can be blocked!
                }
                ownerHealth.TakeDamage(finalDmg, transform.position + Vector3.up * 1.0f);
            }
        }

        private IEnumerator ExternalDotRoutine(IDamageable target, float duration, float interval, float dmgPerTick)
        {
            float elapsed = 0f;
            float tick = Mathf.Max(0.15f, interval);
            while (elapsed < duration)
            {
                yield return new WaitForSeconds(tick);
                elapsed += tick;
                if (target is UnityEngine.Object unityObj && unityObj == null) yield break;
                Vector3 pos = (target as Component)?.transform.position ?? transform.position;
                target.TakeDamage(dmgPerTick, pos);
            }
        }

        private IEnumerator ExternalDelayedLightningRoutine(IDamageable target, Vector3 hitPoint, float delay, float dmg)
        {
            SpawnOptionalVfx(lightningMarkVfxPrefab, hitPoint + Vector3.up * 0.8f);
            yield return new WaitForSeconds(delay);
            if (target is UnityEngine.Object unityObj && unityObj == null) yield break;
            Vector3 pos = (target as Component)?.transform.position ?? hitPoint;
            SpawnOptionalVfx(lightningBoltVfxPrefab, pos + Vector3.up * 0.8f);
            target.TakeDamage(dmg, pos);
        }

        private void StartCooldown(SwordEnchantType type)
        {
            _cooldownMax = GetCooldownForEnchant(type);
            _cooldownRemaining = _cooldownMax;
            cooldownMaxView = _cooldownMax;
            cooldownRemainingView = _cooldownRemaining;
            OnEnchantCooldownUpdated?.Invoke(type, _cooldownRemaining, _cooldownMax);
        }

        private void ApplyBladeTint()
        {
            if (bladeRenderers == null || bladeRenderers.Length == 0)
            {
                return;
            }

            if (_bladeBlock == null) _bladeBlock = new MaterialPropertyBlock();

            if (activeEnchant == SwordEnchantType.None)
            {
                for (int i = 0; i < bladeRenderers.Length; i++)
                {
                    if (bladeRenderers[i] != null) bladeRenderers[i].SetPropertyBlock(null);
                }
                return;
            }

            Color c = GetEnchantColor(activeEnchant);
            for (int i = 0; i < bladeRenderers.Length; i++)
            {
                Renderer r = bladeRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_bladeBlock);
                Material m = r.sharedMaterial;
                if (m != null && m.HasProperty(BaseColorId)) _bladeBlock.SetColor(BaseColorId, c);
                else _bladeBlock.SetColor(ColorId, c);
                r.SetPropertyBlock(_bladeBlock);
            }
        }

        private void SpawnOptionalVfx(GameObject prefab, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject inst = Instantiate(prefab, pos, Quaternion.identity);
            Destroy(inst, vfxLifetime);
        }

        private void ResolveReferences()
        {
            if (meleeAttack == null) meleeAttack = GetComponent<MeleeAttack>();
            if (swordSkills == null) swordSkills = GetComponent<PlayerSwordSkills>();
            if (ownerHealth == null) ownerHealth = GetComponent<HealthComponent>();
            if (ownerMotor == null) ownerMotor = GetComponent<FirstPersonMotor>();
            if (ownerBlockParry == null) ownerBlockParry = GetComponent<PlayerBlockParry>();

            if (bladeRenderers == null || bladeRenderers.Length == 0)
            {
                System.Collections.Generic.List<Renderer> found = new System.Collections.Generic.List<Renderer>();
                Transform swordVisual = FindDeepChild(transform, "SwordVisual");
                if (swordVisual != null)
                {
                    found.AddRange(swordVisual.GetComponentsInChildren<Renderer>(true));
                }

                Transform rightHandSocket = FindDeepChild(transform, "RightHandSocket");
                if (rightHandSocket != null)
                {
                    found.AddRange(rightHandSocket.GetComponentsInChildren<Renderer>(true));
                }

                if (found.Count > 0)
                {
                    bladeRenderers = found.ToArray();
                }
            }
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDeepChild(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        [ContextMenu("Debug: Equip Fire (CD 6s)")] private void DbgFire() => SetActiveEnchant(SwordEnchantType.Fire);
        [ContextMenu("Debug: Equip Slow (1s, CD 5s)")] private void DbgSlow() => SetActiveEnchant(SwordEnchantType.Slow);
        [ContextMenu("Debug: Equip Lightning (2s/20dmg, CD 10s)")] private void DbgLightning() => SetActiveEnchant(SwordEnchantType.Lightning);
        [ContextMenu("Debug: Equip Lifesteal (20%, CD 4s)")] private void DbgLifesteal() => SetActiveEnchant(SwordEnchantType.Lifesteal);
        [ContextMenu("Debug: Equip Bleed (9dmg, CD 7s)")] private void DbgBleed() => SetActiveEnchant(SwordEnchantType.Bleed);
        [ContextMenu("Debug: Equip GuardBreaker (CD 8s)")] private void DbgBreak() => SetActiveEnchant(SwordEnchantType.GuardBreaker);
    }
}
