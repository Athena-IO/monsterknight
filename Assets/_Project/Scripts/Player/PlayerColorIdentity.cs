using System.Collections.Generic;
using Fusion;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Assigns immediate P1 vs P2 visual identity using locked STYLE_BIBLE.md materials under Photon Fusion 2.
    /// P1 = Classic Green (#44FF1A), P2 = Electric Blue (#00B4FF).
    /// </summary>
    public class PlayerColorIdentity : NetworkBehaviour
    {
        [Header("Materials (From Assets/_Project/Materials/)")]
        [SerializeField] private Material player1Material;
        [SerializeField] private Material player2Material;

        [Header("Targets")]
        [SerializeField] private bool preserveBodyTexture = true;
        [SerializeField] private Renderer[] targetRenderers;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private string assignedIdentityView = "Unassigned";

        public bool IsSpawned => Object != null && Object.IsValid;

        private void Awake()
        {
            ResolveRenderersIfMissing();
        }

        public override void Spawned()
        {
            ResolveRenderersIfMissing();
            ApplyIdentityMaterial();
        }

        public void SetTargetRenderers(Renderer[] renderers, bool applyImmediately = true)
        {
            targetRenderers = renderers;
            if (applyImmediately && IsSpawned)
            {
                ApplyIdentityMaterial();
            }
        }

        private void ApplyIdentityMaterial()
        {
            NetworkKnightOwner owner = GetComponent<NetworkKnightOwner>();
            bool isPlayer1 = owner != null ? (bool)owner.IsFirstPlayer : Object.HasStateAuthority;

            Material selectedMaterial = isPlayer1 ? player1Material : player2Material;
            assignedIdentityView = isPlayer1 ? "P1 (Classic Green)" : "P2 (Electric Blue)";

            if (selectedMaterial == null || targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Renderer r = targetRenderers[i];
                if (r != null)
                {
                    r.sharedMaterial = selectedMaterial;
                }
            }
        }

        private void ResolveRenderersIfMissing()
        {
            if (targetRenderers != null && targetRenderers.Length > 0)
            {
                return;
            }

            List<Renderer> found = new List<Renderer>();
            if (preserveBodyTexture)
            {
                AddChildRenderers(FindDeepChild(transform, "TeamRing"), found);
            }
            else
            {
                AddChildRenderers(transform.Find("BodyVisual"), found);
                AddChildRenderers(FindDeepChild(transform, "SwordVisual"), found);
            }

            targetRenderers = found.ToArray();
        }

        private static void AddChildRenderers(Transform root, List<Renderer> list)
        {
            if (root == null) return;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && !list.Contains(renderers[i]))
                {
                    list.Add(renderers[i]);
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
    }
}
