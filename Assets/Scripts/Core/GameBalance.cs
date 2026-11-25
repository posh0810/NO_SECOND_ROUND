using System.Collections.Generic;
using UnityEngine;

// 게임 전체 수치/설정. Assets/Resources/GameBalance.asset 하나만 두고 코드에서 GameBalance.Instance로 사용
[CreateAssetMenu(fileName = "GameBalance", menuName = "Scriptable Objects/Game Balance")]
public class GameBalance : ScriptableObject
{
    private static GameBalance instance;
    public static GameBalance Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<GameBalance>("GameBalance");
            if (instance == null)
            {
                Debug.LogWarning("Resources/GameBalance.asset이 없어 기본값을 사용합니다.");
                instance = CreateInstance<GameBalance>();
            }
            return instance;
        }
    }

    [Header("=== 씬 이름 ===")]
    public string titleScene = "TitleScene";
    public string storyScene = "StoryScene";
    public string mainScene = "MainScene";
    public string battleScene = "BattleScene";
    [Tooltip("파이널 보스 처치 후 이동할 씬 (비우면 타이틀)")]
    public string endingScene = "";
    [Tooltip("시작하기 누르면 스토리(컷 만화)를 먼저 보여줌")]
    public bool playStoryOnStart = true;

    [Header("=== 플레이어 ===")]
    public CharacterStatsSO playerBaseStats;
    public List<CardType> startingCardTypes = new() { CardType.Instinct };
    public int startLevel = 1;
    public int maxLevel = 15;
    public int inventorySlots = 15;

    [Header("=== 전투 ===")]
    [Range(0f, 1f)] public float baseHitRate = 0.95f;
    public int startHandSize = 5;
    public int drawPerTurn = 3;
    [Tooltip("시작 손패 구성: 기본 공격 / 스킬 / 방어·회피·카운터")]
    public int startBasicAttacks = 2;
    public int startSkills = 2;
    public int startDefensives = 1;
    [Tooltip("카드 교체 가능 횟수")]
    public int exchangeLimit = 3;
    [Tooltip("true면 매 턴 교체 횟수 초기화, false면 전투당")]
    public bool exchangeResetsEachTurn = false;

    [Header("=== 행동력(AP) 소모 ===")]
    public int apBasicAttack = 0;
    public int apDefense = 0;
    public int apCounterEvade = 1;
    public int apSkill = 1;
    public int apUltimate = 2;

    [Header("=== 방어 / 회피 / 카운터 ===")]
    public float guardDamageReduction = 0.8f;
    public float counterReflect = 0.8f;
    public float counterReflectBoss = 0.5f;

    [Header("=== 상태이상 기본값 (데이터 value가 0일 때) ===")]
    public float defaultBurnPercent = 0.03f;
    public float defaultBleedPercent = 0.04f;
    public int defaultBleedTurns = 2;
    public float defaultStunProcChance = 0.3f;
    public float defaultAccuracyDown = 0.2f;
    public float defaultDamageTakenUp = 0.2f;

    [Header("=== 보상 ===")]
    public ItemData enhanceStone;
    public ItemData mysticFeather;
    public int mobGold = 500;
    public int mobFeather = 1;
    [Tooltip("전투 종료 후 메인으로 돌아가기까지 대기 (초). 0 이하면 자동 복귀 안 함")]
    public float returnToMainDelay = 2f;

    [Header("=== 회복 노드 ===")]
    public float healNodePercent = 0.25f;

    [Header("=== 상점 ===")]
    [Tooltip("1~4단계 순서")]
    public List<ItemData> armors = new();
    public List<ItemData> weapons = new();
    public ItemData apPotion;
    public ItemData hpPotion;
    public ItemData instinctCardUnlock;
    public ItemData boxingCardUnlock;
    public ItemData aikidoCardUnlock;

    [Header("=== 강화 (이벤트 노드) ===")]
    [Tooltip("종류별 궁극기 카드 (본능/복싱/아이키도). 이벤트 노드 강화로 해금, 전투 중 SP가 차면 전용 자리에 등장")]
    public List<CardData> ultimateCards = new();
    [Tooltip("궁극기 해금 1회에 드는 강화의 돌")]
    public int stonePerUltimateUnlock = 1;
    public int equipUpgradeMax = 3;
    public int featherPerEquipUpgrade = 1;
    [Tooltip("장비 강화 1단계당 장비 능력치 증가 비율")]
    public float equipUpgradeStatBonus = 0.5f;

    [Header("=== 사운드 ===")]
    [Range(1, 10)] public int defaultBgmVolume = 7;
    [Range(1, 10)] public int defaultSfxVolume = 7;
}
