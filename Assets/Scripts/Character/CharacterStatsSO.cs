using UnityEngine;

[CreateAssetMenu(fileName = "CharacterStats", menuName = "Scriptable Objects/CharacterStats")]
public class CharacterStatsSO : ScriptableObject
{
    [Header("=== 기본 스탯 ===")]
    public string characterName;
    public float maxHp = 100f;
    public float attackPower = 20f;
    public float defensePower = 10f;

    [Header("=== 전투 연출 (BattleActionScene Canvas 기준 경로) ===")]
    [Tooltip("이 캐릭터 오브젝트들이 들어 있는 그룹 (예: Cat, ELF, Enemy, Final, Cat/Mob)")]
    public string actionGroup;
    [Tooltip("그룹 안 대기 오브젝트 이름")]
    public string actionIdle;
    [Tooltip("그룹 안 피격 오브젝트 이름 (비우면 대기 유지)")]
    public string actionHit;
    [Tooltip("그룹 안 기본 공격 오브젝트 이름 (스킬 없는 적의 공격 / 플레이어 방어 카드에 대한 반응)")]
    public string actionAttack;

    [Header("=== 효과음 ===")]
    [Tooltip("스킬 없이 기본 공격할 때 효과음 (스킬은 각 스킬 데이터에 넣음)")]
    public SkillSfx attackSfx = new();

    [Header("=== 배경음 ===")]
    [Tooltip("이 적과 싸울 때 배경음 (비우면 전투 씬 기본 배경음)")]
    public AudioClip battleBgm;

    [Header("=== 배경 ===")]
    [Tooltip("이 적과 싸울 때 전투 씬(BattleScene) 배경 (비우면 씬에 놓인 배경 그대로)")]
    public Sprite battleBackground;
    [Tooltip("전투 연출 씬(BattleActionScene) 배경. 비우면 battleBackground 사용")]
    public Sprite actionBackground;
}
