using UnityEngine;

public abstract class CardEffectSO : ScriptableObject
{
    public abstract void Apply(BattleManager bm, PlayerBattleStat player);
}
