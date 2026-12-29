using System;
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

        public bool IsVisible => panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;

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
        /// Replaces the available card pool at runtime if needed.
        /// </summary>
        public void SetCardPool(UpgradeCardData[] pool)
        {
            cardPool = pool;
        }

        /// <summary>
        /// Picks up to 3 unique cards from <see cref="cardPool"/> via <see cref="DraftCardSelector"/>
        /// and opens the draft panel.
        /// </summary>
        public void ShowDraft()
        {
            _selectionHandled = false;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            int slotCount = cardSlots != null ? cardSlots.Length : 0;
            UpgradeCardData[] picks = DraftCardSelector.PickUniqueCards(cardPool, slotCount);

            for (int i = 0; i < slotCount; i++)
            {
                UpgradeCardView slot = cardSlots[i];
                if (slot == null)
                {
                    continue;
                }

                if (i < picks.Length)
                {
                    slot.gameObject.SetActive(true);
                    slot.Bind(picks[i], HandleCardClicked);
                    slot.PlayPopIn(i * 0.045f);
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

        private void HandleCardClicked(UpgradeCardData chosenCard)
        {
            if (_selectionHandled || chosenCard == null)
            {
                return;
            }

            _selectionHandled = true;
            UiSfxPlayer.Instance?.PlayCardPick();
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
