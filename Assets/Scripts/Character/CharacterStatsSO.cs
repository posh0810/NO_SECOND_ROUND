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
}
