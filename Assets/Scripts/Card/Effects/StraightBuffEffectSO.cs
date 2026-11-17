using UnityEngine;

[CreateAssetMenu(menuName = "Card Effects/Straight Buff")]
public class StraightBuffEffectSO : CardEffectSO
{
    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => player.hasStraightBuff = true;
}
