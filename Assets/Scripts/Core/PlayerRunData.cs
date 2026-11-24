using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CardUpgradeEntry { public CardData card; public int level; }

[Serializable]
public class EquipUpgradeEntry { public ItemData item; public int level; }

// 한 판(런) 동안 유지되는 플레이어 진행 데이터
[Serializable]
public class PlayerRunData
{
    [Tooltip("-1 = 최대 체력")]
    public float currentHp = -1f;
    public int gold;
    public int level = 1;
    public int bossesDefeated;

    public Inventory inventory = new();
    public ItemData weapon;
    public ItemData armor;

    public List<CardType> ownedCardTypes = new();
    public List<CardUpgradeEntry> cardUpgrades = new();
    public List<EquipUpgradeEntry> equipUpgrades = new();

    public int CardUpgradeLevel(CardData card)
    {
        if (card == null) return 0;
        foreach (var e in cardUpgrades) if (e.card == card) return e.level;
        return 0;
    }

    public void SetCardUpgradeLevel(CardData card, int level)
    {
        foreach (var e in cardUpgrades) if (e.card == card) { e.level = level; return; }
        cardUpgrades.Add(new CardUpgradeEntry { card = card, level = level });
    }

    public int EquipUpgradeLevel(ItemData item)
    {
        if (item == null) return 0;
        foreach (var e in equipUpgrades) if (e.item == item) return e.level;
        return 0;
    }

    public void SetEquipUpgradeLevel(ItemData item, int level)
    {
        foreach (var e in equipUpgrades) if (e.item == item) { e.level = level; return; }
        equipUpgrades.Add(new EquipUpgradeEntry { item = item, level = level });
    }
}
