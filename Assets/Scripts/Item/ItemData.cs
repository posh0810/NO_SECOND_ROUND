using UnityEngine;

public enum ItemType
{
    Consumable,   // AP/HP 포션
    Weapon,
    Armor,
    Material,     // 강화의 돌, 신비한 깃털
    CardUnlock,   // 복싱/아이키도 카드 해금
}

[CreateAssetMenu(fileName = "ItemData", menuName = "Scriptable Objects/Item/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    [Tooltip("상점 등에서 선택됐을 때 그림 (_on). 비우면 icon 사용")]
    public Sprite iconSelected;
    public ItemType itemType;

    [Header("상점")]
    public int price;
    [Tooltip("장비 단계 (1~4). 해당 판(라운드)에 상점에 풀림")]
    public int tier = 1;

    [Header("인벤토리")]
    public bool stackable = true;
    public int maxStack = 99;

    [Header("장비 능력치")]
    public float attackBonus;
    public float defenseBonus;
    public float maxHpBonus;

    [Header("소모품 효과")]
    [Tooltip("최대 체력 대비 회복 비율")]
    public float healPercent;
    public int apRestore;

    [Header("카드 해금")]
    public CardType unlockCardType;

    public bool IsEquipment => itemType is ItemType.Weapon or ItemType.Armor;
}
