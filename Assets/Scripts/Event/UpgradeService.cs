using UnityEngine;

// 이벤트(대장간) 노드의 강화 로직
// 카드: 카드와 강화의 돌을 올리면 그 카드 종류(본능/복싱/아이키도)의 궁극기 해금. 종류별 1회, 총 3장
// 장비: 신비한 깃털 사용
public static class UpgradeService
{
    // 카드 종류의 궁극기 카드 데이터
    public static CardData UltimateCardOf(CardType type)
        => GameBalance.Instance.ultimateCards.Find(c => c != null && c.cardType == type);

    public static bool IsUltimateUnlocked(CardType type) => GameManager.Ensure().IsUltimateUnlocked(type);

    public static bool CanUpgradeCard(CardData card)
    {
        var gm = GameManager.Ensure();
        var b = GameBalance.Instance;
        return card != null && b.enhanceStone != null
            && !gm.IsUltimateUnlocked(card.cardType)
            && UltimateCardOf(card.cardType) != null
            && gm.run.inventory.Has(b.enhanceStone, b.stonePerUltimateUnlock);
    }

    // 성공하면 해금된 궁극기 카드 반환, 실패하면 null
    public static CardData TryUpgradeCard(CardData card)
    {
        if (card == null) return null;
        var gm = GameManager.Ensure();
        var b = GameBalance.Instance;

        if (gm.IsUltimateUnlocked(card.cardType)) { Debug.Log($"{card.cardType} 궁극기는 이미 해금되었습니다."); return null; }
        if (b.enhanceStone == null || !gm.run.inventory.Has(b.enhanceStone, b.stonePerUltimateUnlock))
        {
            Debug.Log($"강화의 돌이 부족합니다. (필요 {b.stonePerUltimateUnlock}개)");
            return null;
        }
        var ultimate = UltimateCardOf(card.cardType);
        if (ultimate == null) { Debug.LogWarning($"GameBalance에 {card.cardType} 궁극기 카드가 없습니다."); return null; }

        gm.run.inventory.Remove(b.enhanceStone, b.stonePerUltimateUnlock);
        gm.UnlockUltimate(card.cardType);
        Debug.Log($"<color=yellow>카드 강화: {card.cardType} 궁극기 해금! ({ultimate.cardName})</color>");
        return ultimate;
    }

    public static int EquipLevel(ItemData item) => GameManager.Ensure().run.EquipUpgradeLevel(item);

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
