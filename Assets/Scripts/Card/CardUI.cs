using UnityEngine;
using UnityEngine.EventSystems;

public class CardUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CardData cardData;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (cardData == null) return;
        BattleManager.Instance.TryUseCard(cardData);
    }
}
