using System;
using UnityEngine;

namespace MonsterKnight.Combat
{
    /// <summary>
    /// Tracks a data-driven 3-hit melee combo cycle (Slash 1 -> Slash 2 -> Heavy Finisher).
    /// Resets back to Step 0 if the player waits longer than comboResetTime between swings.
    /// </summary>
    public class MeleeComboState : MonoBehaviour
    {
        [Header("Combo Tuning")]
        [Tooltip("Damage multiplier per combo step. Default: 1.0x -> 1.0x -> 1.4x (Heavy Finisher).")]
        [SerializeField] private float[] comboMultipliers = { 1.0f, 1.0f, 1.4f };
        [Tooltip("Seconds allowed after the previous swing before the combo resets back to Step 0.")]
        [Min(0.1f)]
        [SerializeField] private float comboResetTime = 0.9f;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private int lastStepView;
        [SerializeField] private float lastMultiplierView = 1f;
        [SerializeField] private bool lastIsHeavyView;

        /// <summary>
        /// Fired on each consumed swing: (stepIndex, isHeavyFinisher).
        /// </summary>
        public event Action<int, bool> OnComboSwing;

        public int StepCount => comboMultipliers != null && comboMultipliers.Length > 0 ? comboMultipliers.Length : 1;
        public float ComboResetTime => comboResetTime;
        public int LastStep => lastStepView;
        public float LastMultiplier => lastMultiplierView;
        public bool LastWasHeavy => lastIsHeavyView;

        private int _nextStepIndex;
        private float _lastSwingTime = -999f;

        /// <summary>
        /// Advances the combo state for the swing starting now and outputs its step index, multiplier, and heavy flag.
        /// </summary>
        public void ConsumeNextSwing(out int stepIndex, out float damageMultiplier, out bool isHeavy)
        {
            if (comboMultipliers == null || comboMultipliers.Length == 0)
            {
                stepIndex = 0;
                damageMultiplier = 1f;
                isHeavy = false;
                RecordSnapshot(stepIndex, damageMultiplier, isHeavy);
                OnComboSwing?.Invoke(stepIndex, isHeavy);
                return;
            }

            if (_lastSwingTime > -100f && Time.time - _lastSwingTime > comboResetTime)
            {
                _nextStepIndex = 0;
            }

            stepIndex = Mathf.Clamp(_nextStepIndex, 0, comboMultipliers.Length - 1);
            damageMultiplier = Mathf.Max(0f, comboMultipliers[stepIndex]);
            isHeavy = comboMultipliers.Length > 1 && stepIndex == comboMultipliers.Length - 1;

            _lastSwingTime = Time.time;
            _nextStepIndex = (stepIndex + 1) % comboMultipliers.Length;

            RecordSnapshot(stepIndex, damageMultiplier, isHeavy);
            OnComboSwing?.Invoke(stepIndex, isHeavy);
        }

        /// <summary>
        /// Resets the combo back to Step 0 immediately (used on Rematch, Stagger, or Guard interrupt).
        /// </summary>
        public void ResetCombo()
        {
            _nextStepIndex = 0;
            _lastSwingTime = -999f;
            RecordSnapshot(0, comboMultipliers != null && comboMultipliers.Length > 0 ? comboMultipliers[0] : 1f, false);
        }

        private void RecordSnapshot(int stepIndex, float multiplier, bool isHeavy)
        {
            lastStepView = stepIndex;
            lastMultiplierView = multiplier;
            lastIsHeavyView = isHeavy;
        }
    }
}
