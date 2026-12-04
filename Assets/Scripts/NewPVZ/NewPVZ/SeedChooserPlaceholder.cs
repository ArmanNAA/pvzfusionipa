using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ
{
    public sealed class SeedChooserPlaceholder : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
    {
        private Card card;

        internal void Bind(Card value)
        {
            card = value;
        }

        private void OnDisable()
        {
            if (card != null && card.inGameUI != null)
                card.inGameUI.ClearFusionCardHover(card, null);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (card != null && card.inGameUI != null)
                card.inGameUI.ShowCardFusions(card);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (card != null && card.inGameUI != null)
                card.inGameUI.ClearFusionCardHover(card, eventData);
        }
    }
}
