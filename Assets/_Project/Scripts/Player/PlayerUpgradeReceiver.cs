using System;
using System.Collections.Generic;
using MonsterKnight.Upgrades;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Applies UpgradeCardData selections (from Track B's Draft UI) onto RuntimePlayerStats.
    /// Keeps SpecialAbility cards decoupled via OnSpecialAbilityCardPicked until Phase 5.
    /// </summary>
    public class PlayerUpgradeReceiver : MonoBehaviour
    {
        [SerializeField] private RuntimePlayerStats runtimeStats;

        [Header("Debug Testing (Editor)")]
        [Tooltip("Assign any UpgradeCardData asset and use the component context menu in Play Mode.")]
        [SerializeField] private UpgradeCardData debugTestCard;

        private readonly List<UpgradeCardData> _appliedCards = new List<UpgradeCardData>();

        public IReadOnlyList<UpgradeCardData> AppliedCards => _appliedCards;

        public event Action<UpgradeCardData> OnUpgradeApplied;
        public event Action<UpgradeCardData> OnSpecialAbilityCardPicked;

        private void Awake()
        {
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }
        }

        /// <summary>
        /// Applies the selected upgrade card's stat bonus to RuntimePlayerStats.
        /// </summary>
        public void ApplyUpgrade(UpgradeCardData card)
        {
            if (card == null || runtimeStats == null)
            {
                return;
            }

            switch (card.statType)
            {
                case UpgradeStatType.MaxHealth:
                    runtimeStats.AddMaxHp(card.upgradeAmount);
                    break;

                case UpgradeStatType.AttackDamage:
                    runtimeStats.AddAttackDamage(card.upgradeAmount);
                    break;

                case UpgradeStatType.AttackSpeed:
                    runtimeStats.AddAttackSpeed(card.upgradeAmount);
                    break;

                case UpgradeStatType.MoveSpeed:
                    runtimeStats.AddMoveSpeed(card.upgradeAmount);
                    break;

                case UpgradeStatType.SpecialAbility:
                    OnSpecialAbilityCardPicked?.Invoke(card);
                    break;
            }

            _appliedCards.Add(card);
            OnUpgradeApplied?.Invoke(card);
        }

        /// <summary>
        /// Clears applied card history (used on match restart / rematch).
        /// </summary>
        public void ClearAppliedCards()
        {
            _appliedCards.Clear();
        }

        [ContextMenu("Apply Debug Test Card")]
        private void ApplyDebugTestCard()
        {
            if (debugTestCard == null)
            {
                Debug.LogWarning("[PlayerUpgradeReceiver] Assign Debug Test Card first.");
                return;
            }

            if (!Application.isPlaying)
            {
                Debug.LogWarning("[PlayerUpgradeReceiver] Enter Play Mode before applying a test card.");
                return;
            }

            ApplyUpgrade(debugTestCard);
            Debug.Log($"[PlayerUpgradeReceiver] Applied '{debugTestCard.cardTitle}' ({debugTestCard.statType}, +{debugTestCard.upgradeAmount}).");
        }
    }
}
