using MonsterKnight.Combat;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Bridges RuntimePlayerStats to HealthComponent so HealthComponent stays decoupled from player assets.
    /// </summary>
    public class PlayerHealthSync : MonoBehaviour
    {
        [SerializeField] private RuntimePlayerStats runtimeStats;
        [SerializeField] private HealthComponent healthComponent;
        [SerializeField] private bool healOnMaxHpIncrease = true;

        private void Awake()
        {
            if (runtimeStats == null)
            {
                runtimeStats = GetComponent<RuntimePlayerStats>();
            }

            if (healthComponent == null)
            {
                healthComponent = GetComponent<HealthComponent>();
            }
        }

        private void Start()
        {
            if (runtimeStats != null && healthComponent != null)
            {
                healthComponent.Initialize(runtimeStats.MaxHp);
            }
        }

        private void OnEnable()
        {
            if (runtimeStats != null)
            {
                runtimeStats.OnMaxHpIncreased += HandleMaxHpIncreased;
            }
        }

        private void OnDisable()
        {
            if (runtimeStats != null)
            {
                runtimeStats.OnMaxHpIncreased -= HandleMaxHpIncreased;
            }
        }

        private void HandleMaxHpIncreased(float delta)
        {
            if (healthComponent != null)
            {
                healthComponent.IncreaseMaxHp(delta, healOnMaxHpIncrease);
            }
        }
    }
}
