using System;
using System.Collections.Generic;
using UnityEngine;

// 지속 중인 상태이상 1건
[Serializable]
public class ActiveStatus
{
    public StatusEffectType type;
    [Tooltip("남은 턴 (-1 = 영구)")]
    public int turns;
    public float value;
}

// 캐릭터가 가진 상태이상 목록. 플레이어/적 공용
[Serializable]
public class StatusHolder
{
    [SerializeField] private List<ActiveStatus> statuses = new();

    public IReadOnlyList<ActiveStatus> All => statuses;
    public event Action Changed;

    public bool Has(StatusEffectType t) => statuses.Exists(s => s.type == t);
    public int Count(StatusEffectType t) => statuses.FindAll(s => s.type == t).Count;

    // 같은 종류 수치 합산 (중첩 가능한 상태용)
    public float Sum(StatusEffectType t)
    {
        float v = 0f;
        foreach (var s in statuses) if (s.type == t) v += s.value;
        return v;
    }

    public float Max(StatusEffectType t)
    {
        float v = 0f;
        foreach (var s in statuses) if (s.type == t) v = Mathf.Max(v, s.value);
        return v;
    }

    // 면역 확인
    public bool IsImmune(StatusEffectType t) => t switch
    {
        StatusEffectType.Burn => Has(StatusEffectType.ImmuneBurn),
        StatusEffectType.Stun => Has(StatusEffectType.ImmuneStun),
        StatusEffectType.Shock => Has(StatusEffectType.ImmuneShock),
        _ => false,
    };

    // 상태이상 추가. 중첩 불가인데 이미 있거나 면역이면 false
    public bool Add(StatusEffectType t, int turns, float value, bool stackable)
    {
        if (t.IsInstant()) return false;
        if (IsImmune(t)) return false;
        if (!stackable && Has(t)) return false;
        statuses.Add(new ActiveStatus { type = t, turns = turns <= 0 ? -1 : turns, value = value });
        Changed?.Invoke();
        return true;
    }

    public void Remove(StatusEffectType t)
    {
        if (statuses.RemoveAll(s => s.type == t) > 0) Changed?.Invoke();
    }

    public void ClearDebuffs()
    {
        if (statuses.RemoveAll(s => s.type.IsDebuff()) > 0) Changed?.Invoke();
    }

    public void Clear()
    {
        statuses.Clear();
        Changed?.Invoke();
    }

    // 남은 턴 감소, 끝난 상태 제거
    public void Tick()
    {
        bool changed = false;
        for (int i = statuses.Count - 1; i >= 0; i--)
        {
            if (statuses[i].turns < 0) continue;
            if (--statuses[i].turns <= 0) { statuses.RemoveAt(i); changed = true; }
        }
        if (changed) Changed?.Invoke();
    }
}
