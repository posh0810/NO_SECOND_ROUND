using UnityEngine;

public enum CardType
{
    Aikido,
    Boxing,
    Instinct,
}

// 카드 분류 — 시작 손패 비율과 궁극기(SP) 판정에 사용
public enum CardCategory
{
    BasicAttack,   // 기본 공격 (AP 0)
    Skill,         // 스킬 공격 (AP 1)
    Defense,       // 방어 (AP 0)
    CounterEvade,  // 카운터 / 회피 (AP 1)
    Ultimate,      // 궁극기 (AP 2, SP 5 필요)
}

[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardData : ScriptableObject
{
    public string cardName;
    [TextArea(2, 4)]
    public string description;
    public CardType cardType;
    public CardCategory category = CardCategory.BasicAttack;
    public int apCost;
    public CardEffectSO[] effects;
    [Header("Card Art")]
    public Sprite cardArt;
    [Tooltip("사용 가능할 때 보여줄 그림 (궁극기 SP 충전 시 _on 그림). 비우면 cardArt 사용")]
    public Sprite cardArtActive;
    [Tooltip("덱에 넣지 않음 (다른 카드의 활성 그림 전용 등)")]
    public bool excludeFromDeck = false;
    [Header("Player Motion")]
    public PlayerAnim playerAnim = PlayerAnim.None;
    [Header("효과음")]
    public SkillSfx sfx = new();

    public bool IsDefensive => category is CardCategory.Defense or CardCategory.CounterEvade;

    public void Use(BattleManager bm, PlayerBattleStat player)
    {
        Debug.Log($"카드 사용됨: {cardName}");
        foreach (var effect in effects)
            effect?.Apply(bm, player);
    }
}
