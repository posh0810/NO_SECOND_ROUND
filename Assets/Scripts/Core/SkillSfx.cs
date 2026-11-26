using System;
using UnityEngine;

// 기술 효과음 한 세트. 카드 / 보스 스킬 / 적 기본 공격에 넣어서 사용
// use = 기술을 쓰는 순간, hit = 맞는 순간(모션 중간). 비어 있으면 GameBalance의 기본 효과음 사용
[Serializable]
public class SkillSfx
{
    [Tooltip("기술을 쓰는 순간 (모션 시작)")]
    public AudioClip use;
    [Tooltip("맞는 순간 (모션 중간, 효과 적용 시점)")]
    public AudioClip hit;
    [Tooltip("이 기술 효과음 크기 (설정 효과음 볼륨에 곱해짐)")]
    [Range(0f, 1f)] public float volume = 1f;

    public bool IsEmpty => use == null && hit == null;

    // 비어 있으면 fallback 사용
    public static void PlayUse(SkillSfx sfx, SkillSfx fallback = null) => Play(Pick(sfx, fallback, s => s.use));
    public static void PlayHit(SkillSfx sfx, SkillSfx fallback = null) => Play(Pick(sfx, fallback, s => s.hit));

    private static (AudioClip clip, float volume) Pick(SkillSfx sfx, SkillSfx fallback, Func<SkillSfx, AudioClip> get)
    {
        if (sfx != null && get(sfx) != null) return (get(sfx), sfx.volume);
        if (fallback != null && get(fallback) != null) return (get(fallback), fallback.volume);
        return (null, 0f);
    }

    private static void Play((AudioClip clip, float volume) p)
    {
        if (p.clip != null) SoundManager.Instance.PlaySfx(p.clip, p.volume);
    }
}

// 전투 효과음 재생 위치를 한곳에 모음
public static class BattleSfx
{
    private static GameBalance B => GameBalance.Instance;

    public static void CardUse(CardData card) => SkillSfx.PlayUse(card ? card.sfx : null, B.defaultCardSfx);
    public static void CardHit(CardData card) => SkillSfx.PlayHit(card ? card.sfx : null, B.defaultCardSfx);

    // 스킬이 있으면 스킬 효과음, 없으면(기본 공격) 적 데이터의 기본 공격 효과음
    private static SkillSfx EnemySfx(EnemyController e, BossSkillSO skill)
        => skill != null ? skill.sfx : e != null && e.StatsData != null ? e.StatsData.attackSfx : null;

    public static void EnemyUse(EnemyController e, BossSkillSO skill) => SkillSfx.PlayUse(EnemySfx(e, skill), B.defaultEnemySfx);
    public static void EnemyHit(EnemyController e, BossSkillSO skill) => SkillSfx.PlayHit(EnemySfx(e, skill), B.defaultEnemySfx);

    // 적 공격의 결과: 회피면 회피음, 아니면 맞는 소리
    public static void EnemyResult(EnemyController e, BossSkillSO skill, HitReaction reaction)
    {
        if (reaction == HitReaction.Evade) { if (B.playerDodgeSfx) SoundManager.Instance.PlaySfx(B.playerDodgeSfx); }
        else EnemyHit(e, skill);
    }
}
