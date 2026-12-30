using System;
using System.Collections;
using System.Collections.Generic;
using MonsterKnight.Core;
using MonsterKnight.Network;
using MonsterKnight.Player;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Supports UP TO 3 simultaneous Sword Enchants (each with its own independent cooldown!):
    /// - Fire (Burn DOT: 2 dmg / 0.5s for 2s, CD 6s)
    /// - Slow (-35% Move Speed for 1s, Dash REMAINS usable!, CD 5s)
    /// - Lightning (Delayed strike: 20 dmg after 2.0s, CD 10s)
    /// - Lifesteal (Heals 20% of unblocked damage, CD 4s)
    /// - Bleed (3 dmg / 1s for 3s, CD 7s)
    /// - GuardBreaker (Reduces enemy Block mitigation on next guarded hit, ignored by Parry, CD 8s)
    /// </summary>
    public class SwordEnchantSystem : MonoBehaviour
    {
        public const int MaxActiveEnchants = 3;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Data & Active Enchants (Max 3)")]
        [SerializeField] private SwordSkillSpec spec;
        [SerializeField] private List<SwordEnchantType> equippedEnchants = new List<SwordEnchantType>();

        [Header("References")]
        [SerializeField] private MeleeAttack meleeAttack;
        [SerializeField] private PlayerSwordSkills swordSkills;
        [SerializeField] private HealthComponent ownerHealth;
        [SerializeField] private FirstPersonMotor ownerMotor;
        [SerializeField] private PlayerBlockParry ownerBlockParry;
        [Tooltip("Optional blade renderers tinted with the latest equipped enchant color.")]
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
        [SerializeField] private string activeDebuffsView = "None";

        private readonly Dictionary<SwordEnchantType, float> _cooldowns = new Dictionary<SwordEnchantType, float>();
        private readonly List<Coroutine> _incomingLightningRoutines = new List<Coroutine>();
        private readonly List<Coroutine> _outgoingTargetRoutines = new List<Coroutine>();
        private NetworkPvPCombat _pvpCombat;
        private MaterialPropertyBlock _bladeBlock;
        private Coroutine _fireRoutine;
        private Coroutine _bleedRoutine;
        private Coroutine _slowRoutine;
        private bool _isFireActive;
        private bool _isBleedActive;
        private bool _isSlowActive;

        public IReadOnlyList<SwordEnchantType> EquippedEnchants => equippedEnchants;
        public int EquippedCount => equippedEnchants.Count;
        public SwordEnchantType ActiveEnchant => equippedEnchants.Count > 0 ? equippedEnchants[equippedEnchants.Count - 1] : SwordEnchantType.None;

        public float CooldownRemaining => ActiveEnchant != SwordEnchantType.None ? GetEnchantCooldownRemaining(ActiveEnchant) : 0f;
        public float CooldownMax => ActiveEnchant != SwordEnchantType.None ? GetCooldownForEnchant(ActiveEnchant) : 0f;
        public bool IsEnchantReady => ActiveEnchant != SwordEnchantType.None && GetEnchantCooldownRemaining(ActiveEnchant) <= 0.001f;

        public event Action<SwordEnchantType> OnEnchantChanged;
        public event Action<IReadOnlyList<SwordEnchantType>> OnEquippedEnchantsChanged;
        public event Action<SwordEnchantType, float, float> OnEnchantCooldownUpdated;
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
            if (meleeAttack != null) meleeAttack.OnHitTarget += HandleMeleeHit;
            if (swordSkills != null) swordSkills.OnSkillHitTarget += HandleSkillHit;
        }

        private void OnDisable()
        {
            if (meleeAttack != null) meleeAttack.OnHitTarget -= HandleMeleeHit;
            if (swordSkills != null) swordSkills.OnSkillHitTarget -= HandleSkillHit;
            ClearIncomingDebuffs();
            ClearOutgoingTargetRoutines();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < equippedEnchants.Count; i++)
            {
                SwordEnchantType e = equippedEnchants[i];
                if (_cooldowns.TryGetValue(e, out float rem) && rem > 0f)
                {
                    rem = Mathf.Max(0f, rem - dt);
                    _cooldowns[e] = rem;
                    OnEnchantCooldownUpdated?.Invoke(e, rem, GetCooldownForEnchant(e));
                }
            }
        }

        public bool HasEnchant(SwordEnchantType type) => equippedEnchants.Contains(type);

        public bool CanAddEnchant(SwordEnchantType type)
        {
            return type != SwordEnchantType.None && !equippedEnchants.Contains(type) && equippedEnchants.Count < MaxActiveEnchants;
        }

        /// <summary>
        /// Adds an enchant if under the 3-enchant cap and not already equipped.
        /// </summary>
        public bool TryAddEnchant(SwordEnchantType newEnchant)
        {
            if (!CanAddEnchant(newEnchant))
            {
                return false;
            }

            equippedEnchants.Add(newEnchant);
            _cooldowns[newEnchant] = 0f;
            ApplyBladeTint();
            OnEnchantChanged?.Invoke(newEnchant);
            OnEquippedEnchantsChanged?.Invoke(equippedEnchants);
            OnEnchantCooldownUpdated?.Invoke(newEnchant, 0f, GetCooldownForEnchant(newEnchant));
            return true;
        }

        /// <summary>
        /// Replaces the full equipped enchant list cleanly (up to MaxActiveEnchants, deduplicated).
        /// Intended for network replication so remote clients and server match the owner's exact slots.
        /// </summary>
        public void SetEquippedEnchants(IReadOnlyList<SwordEnchantType> enchants)
        {
            equippedEnchants.Clear();
            if (enchants != null)
            {
                for (int i = 0; i < enchants.Count && equippedEnchants.Count < MaxActiveEnchants; i++)
                {
                    SwordEnchantType e = enchants[i];
                    if (e != SwordEnchantType.None && !equippedEnchants.Contains(e))
                    {
                        equippedEnchants.Add(e);
                        if (!_cooldowns.ContainsKey(e))
                        {
                            _cooldowns[e] = 0f;
                        }
                    }
                }
            }

            // Drop cooldown entries for removed enchants
            List<SwordEnchantType> toRemove = null;
            foreach (KeyValuePair<SwordEnchantType, float> pair in _cooldowns)
            {
                if (!equippedEnchants.Contains(pair.Key))
                {
                    if (toRemove == null) toRemove = new List<SwordEnchantType>();
                    toRemove.Add(pair.Key);
                }
            }
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    _cooldowns.Remove(toRemove[i]);
                }
            }

            ApplyBladeTint();
            OnEnchantChanged?.Invoke(ActiveEnchant);
            OnEquippedEnchantsChanged?.Invoke(equippedEnchants);
            for (int i = 0; i < equippedEnchants.Count; i++)
            {
                SwordEnchantType e = equippedEnchants[i];
                OnEnchantCooldownUpdated?.Invoke(e, GetEnchantCooldownRemaining(e), GetCooldownForEnchant(e));
            }
        }

        /// <summary>
        /// Re-applies the active enchant blade tint after another visual effect (e.g., Block/Parry flash) clears its PropertyBlock.
        /// </summary>
        public void ReapplyBladeTint()
        {
            ApplyBladeTint();
        }

        /// <summary>
        /// Backward-compatible setter: clears previous list if None, otherwise adds (up to 3).
        /// </summary>
        public void SetActiveEnchant(SwordEnchantType newEnchant)
        {
            if (newEnchant == SwordEnchantType.None)
            {
                ClearAllEnchants();
                return;
            }

            if (!equippedEnchants.Contains(newEnchant))
            {
                if (equippedEnchants.Count >= MaxActiveEnchants)
                {
                    equippedEnchants.RemoveAt(0);
                }
                equippedEnchants.Add(newEnchant);
            }

            _cooldowns[newEnchant] = 0f;
            ApplyBladeTint();
            OnEnchantChanged?.Invoke(newEnchant);
            OnEquippedEnchantsChanged?.Invoke(equippedEnchants);
            OnEnchantCooldownUpdated?.Invoke(newEnchant, 0f, GetCooldownForEnchant(newEnchant));
        }

        public void ClearAllEnchants()
        {
            equippedEnchants.Clear();
            _cooldowns.Clear();
            ApplyBladeTint();
            OnEnchantChanged?.Invoke(SwordEnchantType.None);
            OnEquippedEnchantsChanged?.Invoke(equippedEnchants);
        }

        public float GetEnchantCooldownRemaining(SwordEnchantType type)
        {
            return _cooldowns.TryGetValue(type, out float rem) ? rem : 0f;
        }

        /// <summary>
        /// Resets debuffs, pending lightning strikes, cooldowns, and equipped enchants for full match Rematch.
        /// </summary>
        public void ResetForRematch()
        {
            ResetAll(clearEnchant: true);
        }

        public void ResetAll(bool clearEnchant = true)
        {
            ClearIncomingDebuffs();
            ClearOutgoingTargetRoutines();
            _cooldowns.Clear();
            if (clearEnchant)
            {
                ClearAllEnchants();
            }
            else
            {
                for (int i = 0; i < equippedEnchants.Count; i++)
                {
                    SwordEnchantType e = equippedEnchants[i];
                    _cooldowns[e] = 0f;
                    OnEnchantCooldownUpdated?.Invoke(e, 0f, GetCooldownForEnchant(e));
                }
            }
        }

        public void ClearIncomingDebuffs()
        {
            if (_fireRoutine != null) { StopCoroutine(_fireRoutine); _fireRoutine = null; }
            if (_bleedRoutine != null) { StopCoroutine(_bleedRoutine); _bleedRoutine = null; }
            if (_slowRoutine != null) { StopCoroutine(_slowRoutine); _slowRoutine = null; }
            for (int i = 0; i < _incomingLightningRoutines.Count; i++)
            {
                if (_incomingLightningRoutines[i] != null) StopCoroutine(_incomingLightningRoutines[i]);
            }
            _incomingLightningRoutines.Clear();
            _isFireActive = false;
            _isBleedActive = false;
            _isSlowActive = false;
            if (ownerMotor != null) ownerMotor.ClearSpeedMultiplier(this);
            RefreshActiveDebuffsView();
        }

        private void ClearOutgoingTargetRoutines()
        {
            for (int i = 0; i < _outgoingTargetRoutines.Count; i++)
            {
                if (_outgoingTargetRoutines[i] != null) StopCoroutine(_outgoingTargetRoutines[i]);
            }
            _outgoingTargetRoutines.Clear();
        }

        public bool TryConsumeGuardBreaker(out float overrideBlockMultiplier)
        {
            overrideBlockMultiplier = spec != null ? spec.guardBreakerBlockDamageMultiplier : 0.55f;
            if (!HasEnchant(SwordEnchantType.GuardBreaker) || GetEnchantCooldownRemaining(SwordEnchantType.GuardBreaker) > 0.001f)
            {
                return false;
            }

            StartCooldown(SwordEnchantType.GuardBreaker);
            return true;
        }

        public void ApplyIncomingEnchant(SwordEnchantType type, Vector3 hitPoint)
        {
            switch (type)
            {
                case SwordEnchantType.Fire:
                    if (_fireRoutine != null) StopCoroutine(_fireRoutine);
                    _isFireActive = true;
                    RefreshActiveDebuffsView();
                    _fireRoutine = StartCoroutine(DotRoutine(
                        spec != null ? spec.fireDuration : 2.0f,
                        spec != null ? spec.fireTickInterval : 0.5f,
                        spec != null ? spec.fireDamagePerTick : 2.0f,
                        () => { _isFireActive = false; _fireRoutine = null; RefreshActiveDebuffsView(); }));
                    SpawnOptionalVfx(fireVfxPrefab, transform.position + Vector3.up * 1.0f);
                    break;

                case SwordEnchantType.Bleed:
                    if (_bleedRoutine != null) StopCoroutine(_bleedRoutine);
                    _isBleedActive = true;
                    RefreshActiveDebuffsView();
                    _bleedRoutine = StartCoroutine(DotRoutine(
                        spec != null ? spec.bleedDuration : 3.0f,
                        spec != null ? spec.bleedTickInterval : 1.0f,
                        spec != null ? spec.bleedDamagePerTick : 3.0f,
                        () => { _isBleedActive = false; _bleedRoutine = null; RefreshActiveDebuffsView(); }));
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
                    Coroutine bolt = null;
                    bolt = StartCoroutine(DelayedLightningRoutine(
                        spec != null ? spec.lightningDelay : 2.0f,
                        spec != null ? spec.lightningDamage : 20.0f,
                        () => { if (bolt != null) _incomingLightningRoutines.Remove(bolt); }));
                    _incomingLightningRoutines.Add(bolt);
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
                SwordEnchantType.Fire => new Color(1f, 0.35f, 0.12f, 1f),
                SwordEnchantType.Slow => new Color(0.2f, 0.84f, 1f, 1f),
                SwordEnchantType.Lightning => new Color(1f, 0.9f, 0.3f, 1f),
                SwordEnchantType.Lifesteal => new Color(0f, 1f, 0.53f, 1f),
                SwordEnchantType.Bleed => new Color(0.8f, 0.12f, 0.24f, 1f),
                SwordEnchantType.GuardBreaker => new Color(0.62f, 0.31f, 0.87f, 1f),
                _ => Color.white
            };
        }

        private void HandleMeleeHit(IDamageable target, Vector3 hitPoint)
        {
            float baseDmg = meleeAttack != null && meleeAttack.LastFinalDamage > 0f
                ? meleeAttack.LastFinalDamage
                : (meleeAttack != null ? 18f * meleeAttack.LastDamageMultiplier : 18f);
            TryProcAllReadyEnchants(target, hitPoint, baseDmg);
        }

        private void HandleSkillHit(IDamageable target, Vector3 hitPoint, float damage, float knockback, SwordSkillId skillId)
        {
            TryProcAllReadyEnchants(target, hitPoint, damage);
        }

        private void TryProcAllReadyEnchants(IDamageable target, Vector3 hitPoint, float hitDamage)
        {
            if (target == null || equippedEnchants.Count == 0)
            {
                return;
            }

            bool isLocalAllowed = meleeAttack == null || meleeAttack.ShouldApplyLocalDamage == null || meleeAttack.ShouldApplyLocalDamage(target);

            for (int i = 0; i < equippedEnchants.Count; i++)
            {
                SwordEnchantType enchant = equippedEnchants[i];
                if (enchant == SwordEnchantType.None || enchant == SwordEnchantType.GuardBreaker)
                {
                    continue;
                }

                if (GetEnchantCooldownRemaining(enchant) > 0.001f)
                {
                    continue;
                }

                StartCooldown(enchant);

                if (enchant == SwordEnchantType.Lifesteal)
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
                    ApplyToLocalTarget(target, hitPoint, enchant);
                }

                OnEnchantTriggeredOnTarget?.Invoke(target, hitPoint, enchant);
            }
        }

        private void ApplyToLocalTarget(IDamageable target, Vector3 hitPoint, SwordEnchantType type)
        {
            if (target is Component comp && comp.TryGetComponent(out SwordEnchantSystem targetSystem))
            {
                targetSystem.ApplyIncomingEnchant(type, hitPoint);
                return;
            }

            switch (type)
            {
                case SwordEnchantType.Fire:
                    TrackOutgoingRoutine(ExternalDotRoutine(target,
                        spec != null ? spec.fireDuration : 2.0f,
                        spec != null ? spec.fireTickInterval : 0.5f,
                        spec != null ? spec.fireDamagePerTick : 2.0f));
                    SpawnOptionalVfx(fireVfxPrefab, hitPoint);
                    break;

                case SwordEnchantType.Bleed:
                    TrackOutgoingRoutine(ExternalDotRoutine(target,
                        spec != null ? spec.bleedDuration : 3.0f,
                        spec != null ? spec.bleedTickInterval : 1.0f,
                        spec != null ? spec.bleedDamagePerTick : 3.0f));
                    SpawnOptionalVfx(bleedVfxPrefab, hitPoint);
                    break;

                case SwordEnchantType.Lightning:
                    TrackOutgoingRoutine(ExternalDelayedLightningRoutine(target, hitPoint,
                        spec != null ? spec.lightningDelay : 2.0f,
                        spec != null ? spec.lightningDamage : 20.0f));
                    break;
            }
        }

        private void TrackOutgoingRoutine(IEnumerator routine)
        {
            Coroutine co = null;
            co = StartCoroutine(RunTrackedRoutine(routine, () =>
            {
                if (co != null) _outgoingTargetRoutines.Remove(co);
            }));
            _outgoingTargetRoutines.Add(co);
        }

        private static IEnumerator RunTrackedRoutine(IEnumerator routine, Action onDone)
        {
            yield return routine;
            onDone?.Invoke();
        }

        private IEnumerator DotRoutine(float duration, float interval, float dmgPerTick, Action onDone)
        {
            float elapsed = 0f;
            float tick = Mathf.Max(0.15f, interval);
            while (elapsed < duration)
            {
                yield return new WaitForSeconds(tick);
                elapsed += tick;
                if (ownerHealth != null && ownerHealth.IsAlive)
                {
                    ownerHealth.TakeDamage(dmgPerTick, transform.position + Vector3.up * 1.0f);
                }
            }
            onDone?.Invoke();
        }

        private IEnumerator SlowRoutine(float duration, float speedMultiplier)
        {
            _isSlowActive = true;
            RefreshActiveDebuffsView();
            if (ownerMotor != null) ownerMotor.SetSpeedMultiplier(this, speedMultiplier);
            yield return new WaitForSeconds(duration);
            if (ownerMotor != null) ownerMotor.ClearSpeedMultiplier(this);
            _isSlowActive = false;
            _slowRoutine = null;
            RefreshActiveDebuffsView();
        }

        private IEnumerator DelayedLightningRoutine(float delay, float dmg, Action onDone)
        {
            SpawnOptionalVfx(lightningMarkVfxPrefab, transform.position + Vector3.up * 1.8f);
            yield return new WaitForSeconds(delay);
            SpawnOptionalVfx(lightningBoltVfxPrefab, transform.position + Vector3.up * 1.0f);

            if (ownerHealth != null && ownerHealth.IsAlive)
            {
                float finalDmg = dmg;
                bool isBlocking = (ownerBlockParry != null && ownerBlockParry.IsBlocking) ||
                                  (_pvpCombat != null && _pvpCombat.IsSpawned && _pvpCombat.SyncedIsBlocking.Value);
                if (isBlocking) finalDmg *= 0.25f;
                ownerHealth.TakeDamage(finalDmg, transform.position + Vector3.up * 1.0f);
            }

            onDone?.Invoke();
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
                if (!target.IsAlive) yield break;
                Vector3 pos = (target as Component)?.transform.position ?? transform.position;
                target.TakeDamage(dmgPerTick, pos);
            }
        }

        private IEnumerator ExternalDelayedLightningRoutine(IDamageable target, Vector3 hitPoint, float delay, float dmg)
        {
            SpawnOptionalVfx(lightningMarkVfxPrefab, hitPoint + Vector3.up * 0.8f);
            yield return new WaitForSeconds(delay);
            if (target is UnityEngine.Object unityObj && unityObj == null) yield break;
            if (!target.IsAlive) yield break;
            Vector3 pos = (target as Component)?.transform.position ?? hitPoint;
            SpawnOptionalVfx(lightningBoltVfxPrefab, pos + Vector3.up * 0.8f);
            target.TakeDamage(dmg, pos);
        }

        private void RefreshActiveDebuffsView()
        {
            if (!_isFireActive && !_isBleedActive && !_isSlowActive)
            {
                activeDebuffsView = "None";
                return;
            }

            List<string> labels = new List<string>(3);
            if (_isFireActive) labels.Add("Fire");
            if (_isBleedActive) labels.Add("Bleed");
            if (_isSlowActive) labels.Add("Slow");
            activeDebuffsView = string.Join(", ", labels);
        }

        private void StartCooldown(SwordEnchantType type)
        {
            float max = GetCooldownForEnchant(type);
            _cooldowns[type] = max;
            OnEnchantCooldownUpdated?.Invoke(type, max, max);
        }

        private void ApplyBladeTint()
        {
            if (bladeRenderers == null || bladeRenderers.Length == 0) return;
            if (_bladeBlock == null) _bladeBlock = new MaterialPropertyBlock();

            SwordEnchantType tintSource = ActiveEnchant;
            if (tintSource == SwordEnchantType.None)
            {
                for (int i = 0; i < bladeRenderers.Length; i++)
                {
                    if (bladeRenderers[i] != null) bladeRenderers[i].SetPropertyBlock(null);
                }
                return;
            }

            Color c = GetEnchantColor(tintSource);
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
            if (_pvpCombat == null) _pvpCombat = GetComponent<NetworkPvPCombat>();

            if (bladeRenderers == null || bladeRenderers.Length == 0)
            {
                List<Renderer> found = new List<Renderer>();
                Transform swordVisual = FindDeepChild(transform, "SwordVisual");
                if (swordVisual != null) found.AddRange(swordVisual.GetComponentsInChildren<Renderer>(true));
                Transform rightHandSocket = FindDeepChild(transform, "RightHandSocket");
                if (rightHandSocket != null) found.AddRange(rightHandSocket.GetComponentsInChildren<Renderer>(true));
                if (found.Count > 0) bladeRenderers = found.ToArray();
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

        [ContextMenu("Debug: Equip Fire (CD 6s)")] private void DbgFire() => TryAddEnchant(SwordEnchantType.Fire);
        [ContextMenu("Debug: Equip Slow (1s, CD 5s)")] private void DbgSlow() => TryAddEnchant(SwordEnchantType.Slow);
        [ContextMenu("Debug: Equip Lightning (2s/20dmg, CD 10s)")] private void DbgLightning() => TryAddEnchant(SwordEnchantType.Lightning);
        [ContextMenu("Debug: Equip Lifesteal (20%, CD 4s)")] private void DbgLifesteal() => TryAddEnchant(SwordEnchantType.Lifesteal);
        [ContextMenu("Debug: Equip Bleed (9dmg, CD 7s)")] private void DbgBleed() => TryAddEnchant(SwordEnchantType.Bleed);
        [ContextMenu("Debug: Equip GuardBreaker (CD 8s)")] private void DbgBreak() => TryAddEnchant(SwordEnchantType.GuardBreaker);
        [ContextMenu("Debug: Clear All Enchants")] private void DbgClear() => ClearAllEnchants();
    }
}
