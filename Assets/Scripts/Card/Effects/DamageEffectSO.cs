using UnityEngine;

[CreateAssetMenu(menuName = "Card Effects/Damage")]
public class DamageEffectSO : CardEffectSO
{
    public float damage;

    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => bm.DamageBoss(damage);
}
