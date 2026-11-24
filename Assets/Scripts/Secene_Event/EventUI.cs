using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 이벤트(대장간/강화) 씬. 카드나 장비를 올려두고 강화하기를 누르면 강화
public class EventUI : MonoBehaviour
{
    [Header("런타임 (UI에서 선택)")]
    [SerializeField] private CardData selectedCard;
    [SerializeField] private ItemData selectedEquipment;

    // UI 연결용: 성공 여부, 강화된 카드(장비면 null), 강화된 장비(카드면 null)
    public event Action<bool, CardData, ItemData> UpgradeFinished;

    public CardData SelectedCard => selectedCard;
    public ItemData SelectedEquipment => selectedEquipment;

    // 강화 슬롯에 카드 올리기
    public void SelectCard(CardData card)
    {
        selectedCard = card;
        selectedEquipment = null;
    }

    // 강화 슬롯에 장비 올리기
    public void SelectEquipment(ItemData item)
    {
        selectedEquipment = item;
        selectedCard = null;
    }

    public bool CanUpgrade => selectedCard ? UpgradeService.CanUpgradeCard(selectedCard)
                           : selectedEquipment && UpgradeService.CanUpgradeEquipment(selectedEquipment);

    // 강화하기 버튼
    public void OnClickUpgrade()
    {
        bool ok = false;
        if (selectedCard) ok = UpgradeService.TryUpgradeCard(selectedCard);
        else if (selectedEquipment) ok = UpgradeService.TryUpgradeEquipment(selectedEquipment);
        else Debug.LogWarning("강화할 카드나 장비를 올려주세요.");
        UpgradeFinished?.Invoke(ok, selectedCard, selectedEquipment);
    }

    public void OnClickExit()
    {
        SceneManager.LoadScene(GameBalance.Instance.mainScene);
    }
}
