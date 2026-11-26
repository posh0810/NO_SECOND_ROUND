using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 이벤트 선택창의 한 칸 (아이콘 + 이름). EventUI가 실행 중에 템플릿을 복제해서 채움
public class EventPickEntry : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button button;

    private static readonly Color Disabled = new(0.45f, 0.45f, 0.45f, 1f);

    public void Set(Sprite sprite, string text, bool interactable, Action onClick)
    {
        if (icon)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
            icon.color = interactable ? Color.white : Disabled;
        }
        if (label) label.text = text;
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = interactable;
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }
    }
}
