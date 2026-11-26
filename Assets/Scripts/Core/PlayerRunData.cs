using System;
using System.Collections.Generic;
using UnityEngine;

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
    [Tooltip("이벤트 노드 강화로 해금한 궁극기 종류")]
    public List<CardType> unlockedUltimates = new();
    public List<EquipUpgradeEntry> equipUpgrades = new();
    [Tooltip("스토리 노드를 본 라운드 번호 (전부 보고 최종 보스를 잡으면 해피엔딩)")]
    public List<int> storyNodesSeen = new();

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
