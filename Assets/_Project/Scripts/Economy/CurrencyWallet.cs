using System;
using UnityEngine;

namespace MonsterKnight.Economy
{
    /// <summary>
    /// Tracks a player's unspent Classic Green Monster cans without any UI dependency.
    /// Emits <see cref="OnChanged"/> whenever the balance updates.
    /// </summary>
    public class CurrencyWallet : MonoBehaviour
    {
        [Header("Initial Balance")]
        [SerializeField, Min(0)]
        private int startingCans = 0;

        /// <summary>
        /// Current number of unspent Classic Green Monster cans.
        /// </summary>
        public int ClassicCans { get; private set; }

        /// <summary>
        /// Fired after any balance change with the updated <see cref="ClassicCans"/> total.
        /// </summary>
        public event Action<int> OnChanged;

        private void Awake()
        {
            ClassicCans = Mathf.Max(0, startingCans);
        }

        /// <summary>
        /// Adds a positive amount of Classic Green cans to the wallet.
        /// </summary>
        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            ClassicCans += amount;
            OnChanged?.Invoke(ClassicCans);
        }

        /// <summary>
        /// Attempts to spend <paramref name="amount"/> Classic Green cans.
        /// Returns true if the balance was sufficient and deducted; otherwise false.
        /// </summary>
        public bool TrySpend(int amount)
        {
            if (amount <= 0 || ClassicCans < amount)
            {
                return false;
            }

            ClassicCans -= amount;
            OnChanged?.Invoke(ClassicCans);
            return true;
        }

        /// <summary>
        /// Deducts a fraction of unspent Classic Green cans (e.g. 0.25 on Second Wind death),
        /// never dropping below zero, and returns the exact number of cans removed.
        /// </summary>
        public int ApplyDeathPenalty(float fraction)
        {
            if (ClassicCans <= 0 || fraction <= 0f)
            {
                return 0;
            }

            float clampedFraction = Mathf.Clamp01(fraction);
            int penalty = Mathf.Clamp(Mathf.RoundToInt(ClassicCans * clampedFraction), 0, ClassicCans);
            if (penalty <= 0)
            {
                return 0;
            }

            ClassicCans -= penalty;
            OnChanged?.Invoke(ClassicCans);
            return penalty;
        }

        /// <summary>
        /// Restores the wallet back to <see cref="startingCans"/> for a clean match restart.
        /// </summary>
        public void ResetWallet()
        {
            ClassicCans = Mathf.Max(0, startingCans);
            OnChanged?.Invoke(ClassicCans);
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Add 5 Cans")]
        private void DebugAddFive()
        {
            Add(5);
            Debug.Log($"[CurrencyWallet] ClassicCans = {ClassicCans}", this);
        }

        [ContextMenu("Test/Spend 3 Cans")]
        private void DebugSpendThree()
        {
            bool spent = TrySpend(3);
            Debug.Log($"[CurrencyWallet] TrySpend(3) -> {spent} | ClassicCans = {ClassicCans}", this);
        }

        [ContextMenu("Test/Apply 25% Death Penalty")]
        private void DebugApplyTwentyFivePercentPenalty()
        {
            int removed = ApplyDeathPenalty(0.25f);
            Debug.Log($"[CurrencyWallet] ApplyDeathPenalty(0.25f) removed {removed} | ClassicCans = {ClassicCans}", this);
        }
#endif
    }
}
