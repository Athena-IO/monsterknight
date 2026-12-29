using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Player
{
    /// <summary>
    /// Assigns immediate P1 vs P2 visual identity using locked STYLE_BIBLE.md materials:
    /// P1 (Host) = Mat_Can_Classic (#44FF1A), P2 (Client) = Mat_Can_Blue (#00B4FF).
    /// Uses sharedMaterial so zero runtime material copies are created and MaterialPropertyBlock flashes work seamlessly.
    /// </summary>
    public class PlayerColorIdentity : NetworkBehaviour
    {
        [Header("Materials (From Assets/_Project/Materials/)")]
        [SerializeField] private Material player1Material;
        [SerializeField] private Material player2Material;

        [Header("Targets")]
        [Tooltip("When true, preserves textured 3D armor (e.g. KayKit Knight) and only colors TeamRing / assigned targetRenderers.")]
        [SerializeField] private bool preserveBodyTexture = true;
        [Tooltip("If empty and preserveBodyTexture is true, auto-finds child named 'TeamRing'.")]
        [SerializeField] private Renderer[] targetRenderers;

        [Header("Debug (Read-Only Snapshot)")]
        [SerializeField] private string assignedIdentityView = "Unassigned";

        private void Awake()
        {
            ResolveRenderersIfMissing();
        }

        public override void OnNetworkSpawn()
        {
            ResolveRenderersIfMissing();
            ApplyIdentityMaterial();
        }

        public void SetTargetRenderers(Renderer[] renderers, bool applyImmediately = true)
        {
            targetRenderers = renderers;
            if (applyImmediately && NetworkManager != null && IsSpawned)
            {
                ApplyIdentityMaterial();
            }
        }

        private void ApplyIdentityMaterial()
        {
            if (NetworkManager == null)
            {
                return;
            }

            bool isPlayer1 = OwnerClientId == NetworkManager.ServerClientId;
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
            if (root == null)
            {
                return;
            }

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
                if (child.name == targetName)
                {
                    return child;
                }

                Transform nested = FindDeepChild(child, targetName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}
