using System.Collections.Generic;
using UnityEngine;

// 상점 로직. 한 판(라운드)마다 갑옷 1, 무기 1(라운드 단계), AP 포션, HP 포션 + 미해금 카드 팩
public static class ShopService
{
    public static List<ItemData> GetStock()
    {
        var b = GameBalance.Instance;
        var gm = GameManager.Ensure();
        int tier = Mathf.Clamp(gm.roundNumber, 1, Mathf.Max(1, Mathf.Max(b.armors.Count, b.weapons.Count)));
        var list = new List<ItemData>();

        var armor = Pick(b.armors, tier);
        var weapon = Pick(b.weapons, tier);
        if (armor) list.Add(armor);
        if (weapon) list.Add(weapon);
        if (b.apPotion) list.Add(b.apPotion);
        if (b.hpPotion) list.Add(b.hpPotion);
        if (b.instinctCardUnlock) list.Add(b.instinctCardUnlock);
        if (b.boxingCardUnlock) list.Add(b.boxingCardUnlock);
        if (b.aikidoCardUnlock) list.Add(b.aikidoCardUnlock);
        return list;
    }

    private static ItemData Pick(List<ItemData> items, int tier)
        => items != null && items.Count > 0 ? items[Mathf.Clamp(tier - 1, 0, items.Count - 1)] : null;

    // 이미 가진 장비/해금된 카드는 다시 살 수 없음. 포션은 제한 없음
    public static bool IsSoldOut(ItemData item)
    {
        var gm = GameManager.Ensure();
        if (item == null) return true;
        if (item.itemType == ItemType.CardUnlock) return gm.OwnsCardType(item.unlockCardType);
        if (item.IsEquipment) return gm.run.inventory.Has(item) || gm.run.weapon == item || gm.run.armor == item;
        return false;
    }

    public static bool CanBuy(ItemData item)
    {
        var gm = GameManager.Ensure();
        if (item == null || IsSoldOut(item) || gm.run.gold < item.price) return false;
        if (item.itemType != ItemType.CardUnlock && !gm.run.inventory.HasFreeSlotFor(item)) return false;
        return true;
    }

    // 재화가 모자라면 아무 반응 없이 false
    public static bool TryBuy(ItemData item)
    {
        if (!CanBuy(item)) return false;
        var gm = GameManager.Instance;
        gm.TrySpendGold(item.price);

        switch (item.itemType)
        {
            case ItemType.CardUnlock:
                gm.UnlockCardType(item.unlockCardType);
                break;
            default:
                gm.run.inventory.Add(item);
                // 장비는 바로 착용
                if (item.IsEquipment) gm.Equip(item);
                break;
        }
        Debug.Log($"<color=yellow>구매: {item.itemName} (-{item.price}G, 남은 골드 {gm.run.gold})</color>");
        return true;
    }
}
