using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 상점 아이템 한 칸. 아이템 이미지와 가격 표시, 클릭을 ShopUI로 전달
public class ShopItemSlot : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text priceText;
    [Tooltip("선택 그림(_on)이 없는 아이템을 선택했을 때 크기")]
    [SerializeField] private float selectedScale = 1.08f;

    public ItemData Item { get; private set; }

    private ShopUI owner;
    private Vector3 baseScale = Vector3.one;

    public void Init(ShopUI shop)
    {
        owner = shop;
        if (icon) baseScale = icon.rectTransform.localScale;
    }

    public void SetItem(ItemData item)
    {
        Item = item;
        gameObject.SetActive(item != null);
        if (item == null) return;
        if (priceText) priceText.text = item.price.ToString();
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (Item == null || icon == null) return;
        bool hasOn = Item.iconSelected != null;
        icon.sprite = selected && hasOn ? Item.iconSelected : Item.icon;
        icon.rectTransform.localScale = selected && !hasOn ? baseScale * selectedScale : baseScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && owner) owner.OnSlotClicked(this);
    }
}
