using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int count;
    public bool IsEmpty => item == null || count <= 0;
}

// 가방. 칸 수 고정, 중첩 아이템은 한 칸에 개수로 쌓임
[Serializable]
public class Inventory
{
    [SerializeField] private List<InventorySlot> slots = new();

    public IReadOnlyList<InventorySlot> Slots => slots;
    public event Action Changed;

    public void Init(int slotCount)
    {
        slots.Clear();
        for (int i = 0; i < slotCount; i++) slots.Add(new InventorySlot());
        Changed?.Invoke();
    }

    public int CountOf(ItemData item)
    {
        int n = 0;
        foreach (var s in slots) if (s.item == item) n += s.count;
        return n;
    }

    public bool Has(ItemData item, int amount = 1) => CountOf(item) >= amount;

    // 넣을 수 있는 만큼 넣고, 다 넣었으면 true
    public bool Add(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        int left = amount;

        if (item.stackable)
        {
            foreach (var s in slots)
            {
                if (s.item != item || s.count >= item.maxStack) continue;
                int put = Mathf.Min(left, item.maxStack - s.count);
                s.count += put; left -= put;
                if (left == 0) break;
            }
        }

        foreach (var s in slots)
        {
            if (left == 0) break;
            if (!s.IsEmpty) continue;
            int put = item.stackable ? Mathf.Min(left, item.maxStack) : 1;
            s.item = item; s.count = put; left -= put;
        }

        Changed?.Invoke();
        if (left > 0) Debug.LogWarning($"가방이 가득 차서 {item.itemName} {left}개를 넣지 못했습니다.");
        return left == 0;
    }

    public bool Remove(ItemData item, int amount = 1)
    {
        if (!Has(item, amount)) return false;
        int left = amount;
        for (int i = slots.Count - 1; i >= 0 && left > 0; i--)
        {
            var s = slots[i];
            if (s.item != item) continue;
            int take = Mathf.Min(left, s.count);
            s.count -= take; left -= take;
            if (s.count <= 0) { s.item = null; s.count = 0; }
        }
        Changed?.Invoke();
        return true;
    }

    public bool HasFreeSlotFor(ItemData item)
    {
        foreach (var s in slots)
            if (s.IsEmpty || (item.stackable && s.item == item && s.count < item.maxStack)) return true;
        return false;
    }
}
