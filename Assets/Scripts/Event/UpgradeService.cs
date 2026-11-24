using UnityEngine;

// 이벤트(대장간) 노드의 강화 로직
// 카드: 강화의 돌 사용, 카드 디자인별 최대 3단계
// 장비: 신비한 깃털 사용
public static class UpgradeService
{
    public static int CardLevel(CardData card) => GameManager.Ensure().run.CardUpgradeLevel(card);
    public static int EquipLevel(ItemData item) => GameManager.Ensure().run.EquipUpgradeLevel(item);

    public static bool CanUpgradeCard(CardData card)
    {
        var gm = GameManager.Ensure();
        var b = GameBalance.Instance;
        return card != null && b.enhanceStone != null
            && CardLevel(card) < b.cardUpgradeMax
            && gm.run.inventory.Has(b.enhanceStone, b.stonePerCardUpgrade);
    }

    public static bool TryUpgradeCard(CardData card)
    {
        if (!CanUpgradeCard(card)) return false;
        var gm = GameManager.Instance;
        var b = GameBalance.Instance;
        gm.run.inventory.Remove(b.enhanceStone, b.stonePerCardUpgrade);
        int lv = CardLevel(card) + 1;
        gm.run.SetCardUpgradeLevel(card, lv);
        Debug.Log($"<color=yellow>카드 강화: {card.cardName} → {lv}단계 (데미지 +{lv * b.cardUpgradeDamageBonus * 100f:F0}%)</color>");
        return true;
    }

    public static bool CanUpgradeEquipment(ItemData item)
    {
        var gm = GameManager.Ensure();
        var b = GameBalance.Instance;
        bool owned = item != null && (gm.run.inventory.Has(item) || gm.run.weapon == item || gm.run.armor == item);
        return owned && item.IsEquipment && b.mysticFeather != null
            && EquipLevel(item) < b.equipUpgradeMax
            && gm.run.inventory.Has(b.mysticFeather, b.featherPerEquipUpgrade);
    }

    public static bool TryUpgradeEquipment(ItemData item)
    {
        if (!CanUpgradeEquipment(item)) return false;
        var gm = GameManager.Instance;
        var b = GameBalance.Instance;
        gm.run.inventory.Remove(b.mysticFeather, b.featherPerEquipUpgrade);
        int lv = EquipLevel(item) + 1;
        gm.run.SetEquipUpgradeLevel(item, lv);
        Debug.Log($"<color=yellow>장비 강화: {item.itemName} → {lv}단계</color>");
        return true;
    }
}
