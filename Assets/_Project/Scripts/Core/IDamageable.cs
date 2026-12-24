using UnityEngine;

namespace MonsterKnight.Core
{
    /// <summary>
    /// Shared damage contract implemented by Players, NPC enemies, and Training Dummies.
    /// Allows MeleeAttack to hit any target without depending on concrete classes.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
