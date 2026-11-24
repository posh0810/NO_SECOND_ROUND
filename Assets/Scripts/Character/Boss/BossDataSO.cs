using System.Collections.Generic;
using UnityEngine;

// 보스 데이터. CharacterStatsSO를 상속해서 BattleNodeData.enemyData / EnemyController에 그대로 넣을 수 있음
[CreateAssetMenu(fileName = "BossData", menuName = "Scriptable Objects/Boss/BossData")]
public class BossDataSO : CharacterStatsSO
{
    [Header("=== 보스 정보 ===")]
    public string bossTitle;
    [TextArea(2, 6)] public string personality;

    [Header("=== 특성 / 스킬 (넣고 빼서 관리) ===")]
    public List<BossTraitSO> traits = new();
    public List<BossSkillSO> skills = new();

    [Header("=== 함께 싸우는 아군 / 직속 잡몹 ===")]
    [Tooltip("BossDataSO = 함께 싸우는 보스(별도 행동), 그 외 = 보스 곁의 수하(공격 대상, 행동 안 함)")]
    public List<CharacterStatsSO> companions = new();
    public CharacterStatsSO minion;

    [Header("=== 처치 보상 ===")]
    public int goldReward = 0;
    public int enhanceStoneReward = 1;
    [Tooltip("처치 시 레벨 상승량")]
    public int levelReward = 5;
    [Tooltip("처치하면 게임 클리어 (파이널 보스)")]
    public bool isFinalBoss = false;

    public IEnumerable<BossSkillSO> SkillsInPhase(BossPhase phase)
    {
        foreach (var s in skills)
            if (s != null && (s.phase == BossPhase.Any || s.phase == phase))
                yield return s;
    }
}
