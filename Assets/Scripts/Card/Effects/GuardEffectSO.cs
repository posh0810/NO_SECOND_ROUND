using UnityEngine;

[CreateAssetMenu(menuName = "Card Effects/Guard")]
public class GuardEffectSO : CardEffectSO
{
    public override void Apply(BattleManager bm, PlayerBattleStat player)
        => player.isGuarding = true;
}
