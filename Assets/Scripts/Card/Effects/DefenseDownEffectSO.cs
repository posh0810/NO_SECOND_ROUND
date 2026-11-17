using UnityEngine;

// 상대 방어력을 N턴간 감소
[CreateAssetMenu(menuName = "Card Effects/Defense Down")]
public class DefenseDownEffectSO : CardEffectSO
{
    [Tooltip("방어력 감소 비율 (0.3 = 30%)")]
    [Range(0f, 1f)] public float defenseDownPercent = 0.3f;
    [Min(1)] public int turns = 2;

    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => bm.DefenseDownBoss(defenseDownPercent, turns);
}
