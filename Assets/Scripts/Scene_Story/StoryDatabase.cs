using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 스토리 한 편. 이미지 여러 장이면 순서대로 이어서 스크롤 (아주 긴 만화는 잘라서 여러 장으로 넣기)
[Serializable]
public class StoryPages
{
    public List<Sprite> pages = new();
    [Tooltip("이 스토리 동안 배경음 (비우면 스토리 씬 기본 배경음)")]
    public AudioClip bgm;
    public bool IsEmpty => pages == null || pages.All(p => p == null);
}

[Serializable]
public class CharacterStory
{
    [Tooltip("이 적(잡몹/보스)을 잡았을 때 스토리")]
    public CharacterStatsSO character;
    public StoryPages story = new();
}

// 스토리 이미지 목록. Assets/Resources/StoryDatabase.asset 하나만 두고 StoryDatabase.Instance로 사용
// 비어 있는 스토리는 건너뛰고 바로 다음 화면으로 감
[CreateAssetMenu(fileName = "StoryDatabase", menuName = "Scriptable Objects/Story Database")]
public class StoryDatabase : ScriptableObject
{
    private static StoryDatabase instance;
    public static StoryDatabase Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<StoryDatabase>("StoryDatabase");
            if (instance == null) instance = CreateInstance<StoryDatabase>();
            return instance;
        }
    }

    [Header("=== 게임 시작하기 ===")]
    public StoryPages intro = new();

    [Header("=== 스토리 노드 (1라운드 = 0번) ===")]
    public List<StoryPages> storyNodes = new();

    [Header("=== 적 처치 (잡몹 / 보스) ===")]
    public List<CharacterStory> victoryStories = new();

    [Header("=== 엔딩 ===")]
    [Tooltip("스토리 노드를 전부 보고 최종 보스 처치")]
    public StoryPages happyEnding = new();
    [Tooltip("스토리 노드를 하나라도 못 보고 최종 보스 처치")]
    public StoryPages normalEnding = new();
    [Tooltip("전투 패배")]
    public StoryPages badEnding = new();

    public StoryPages StoryNodeOf(int round)
    {
        int i = round - 1;
        return i >= 0 && i < storyNodes.Count ? storyNodes[i] : null;
    }

    public StoryPages VictoryOf(CharacterStatsSO enemy)
        => enemy == null ? null : victoryStories.FirstOrDefault(v => v != null && v.character == enemy)?.story;
}
