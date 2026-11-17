using UnityEngine;

// 1턴간 회피 상태. 회피 성공 시 상대 공격력 비례로 반격
[CreateAssetMenu(menuName = "Card Effects/Evasion Counter")]
public class EvasionCounterEffectSO : CardEffectSO
{
    [Range(0f, 1f)] public float evasionChance = 0.7f;
    [Tooltip("회피 성공 시 반격 데미지 = 상대 공격력 × 이 값")]
    public float counterAttackPercent = 0.8f;

    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => player.SetEvasion(evasionChance, counterAttackPercent);
}
