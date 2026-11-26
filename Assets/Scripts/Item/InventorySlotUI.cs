using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 가방 한 칸: 아이콘, 개수, 장착/강화 표시. InventoryUI가 템플릿을 복제해서 채움
public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image frame;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text tagText;
    [SerializeField] private Color normalColor = new(1f, 1f, 1f, 0.35f);
    [SerializeField] private Color selectedColor = new(1f, 0.82f, 0.3f, 0.9f);

    public void Set(ItemData item, int count, string tag, bool selected, Action onClick)
    {
        if (icon)
        {
            icon.sprite = item ? item.icon : null;
            icon.enabled = item && item.icon;
            icon.preserveAspect = true;
        }
        if (countText) countText.text = item && item.stackable && count > 1 ? $"x{count}" : "";
        if (tagText) tagText.text = tag ?? "";
        if (frame) frame.color = selected && item ? selectedColor : normalColor;
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = item != null;
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }
    }
}
