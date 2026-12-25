using System;
using System.Collections.Generic;
using MonsterKnight.Upgrades;
using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Displays 3 distinct upgrade cards after a wave completes and emits <see cref="OnCardSelected"/>.
    /// Keeps selection logic decoupled from player stats and wave flow.
    /// </summary>
    public class DraftPanelUI : MonoBehaviour
    {
        [Header("UI Layout")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UpgradeCardView[] cardSlots = new UpgradeCardView[3];

        [Header("Card Pool")]
        [SerializeField] private UpgradeCardData[] cardPool;

        [Header("Sandbox Testing")]
        [Tooltip("Automatically opens the 3-card draft on Start when testing inside UI_Sandbox.")]
        [SerializeField] private bool showOnStart = true;

        /// <summary>
        /// Fired once when the player clicks one of the displayed upgrade cards.
        /// </summary>
        public event Action<UpgradeCardData> OnCardSelected;

        private readonly List<UpgradeCardData> _shuffledPool = new List<UpgradeCardData>();
        private bool _selectionHandled;

        private void Awake()
        {
            if ((cardSlots == null || cardSlots.Length == 0 || HasNullSlot()) && panelRoot != null)
            {
                cardSlots = panelRoot.GetComponentsInChildren<UpgradeCardView>(true);
            }
        }

        private bool HasNullSlot()
        {
            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

        private void Start()
        {
            if (showOnStart)
            {
                ShowDraft();
            }
            else
            {
                HideDraft();
            }
        }

        /// <summary>
        /// Picks up to 3 unique cards from <see cref="cardPool"/> and opens the draft panel.
        /// </summary>
        public void ShowDraft()
        {
            _selectionHandled = false;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            List<UpgradeCardData> picks = PickUniqueCards(cardSlots != null ? cardSlots.Length : 0);

            for (int i = 0; i < cardSlots.Length; i++)
            {
                UpgradeCardView slot = cardSlots[i];
                if (slot == null)
                {
                    continue;
                }

                if (i < picks.Count)
                {
                    slot.gameObject.SetActive(true);
                    slot.Bind(picks[i], HandleCardClicked);
                }
                else
                {
                    slot.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Hides the draft panel overlay.
        /// </summary>
        public void HideDraft()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private List<UpgradeCardData> PickUniqueCards(int count)
        {
            _shuffledPool.Clear();

            if (cardPool != null)
            {
                for (int i = 0; i < cardPool.Length; i++)
                {
                    if (cardPool[i] != null && !_shuffledPool.Contains(cardPool[i]))
                    {
                        _shuffledPool.Add(cardPool[i]);
                    }
                }
            }

            // Fisher-Yates shuffle to guarantee unique picks without repeats.
            for (int i = _shuffledPool.Count - 1; i > 0; i--)
            {
                int swapIndex = UnityEngine.Random.Range(0, i + 1);
                (_shuffledPool[i], _shuffledPool[swapIndex]) = (_shuffledPool[swapIndex], _shuffledPool[i]);
            }

            int pickCount = Mathf.Min(count, _shuffledPool.Count);
            if (_shuffledPool.Count > pickCount)
            {
                _shuffledPool.RemoveRange(pickCount, _shuffledPool.Count - pickCount);
            }

            return _shuffledPool;
        }

        private void HandleCardClicked(UpgradeCardData chosenCard)
        {
            if (_selectionHandled || chosenCard == null)
            {
                return;
            }

            _selectionHandled = true;
            Debug.Log($"[DraftPanelUI] Selected card: {chosenCard.cardTitle} ({chosenCard.valueDisplayText})", this);

            HideDraft();
            OnCardSelected?.Invoke(chosenCard);
        }

#if UNITY_EDITOR
        [ContextMenu("Test/Show Draft")]
        private void DebugShowDraft()
        {
            ShowDraft();
        }
#endif
    }
}
