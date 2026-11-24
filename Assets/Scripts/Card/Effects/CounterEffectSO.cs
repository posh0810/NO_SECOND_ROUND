using UnityEngine;

// 카운터 상태: 다음 피격 시 받은 피해의 80%(보스 50%) 반사. 이때 상대 공격은 빗나가지 않음
[CreateAssetMenu(menuName = "Card Effects/Counter")]
public class CounterEffectSO : CardEffectSO
{
    public override void Apply(BattleManager bm, PlayerBattleStat player) => player.SetCounter();
}
