using UnityEngine;

[CreateAssetMenu(menuName = "Card Effects/Stun")]
public class StunEffectSO : CardEffectSO
{
    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => bm.StunBoss();
}
