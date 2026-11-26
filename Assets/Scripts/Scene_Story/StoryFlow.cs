using UnityEngine;
using UnityEngine.SceneManagement;

// 어떤 스토리를 보여주고 끝나면 어디로 갈지 정해서 StoryScene을 엶
// 스토리가 비어 있으면 StoryScene을 거치지 않고 바로 다음 씬으로 감
public static class StoryFlow
{
    public static StoryPages Pending { get; private set; }
    public static string NextScene { get; private set; }

    private static GameBalance B => GameBalance.Instance;
    private static StoryDatabase DB => StoryDatabase.Instance;

    public static void Play(StoryPages story, string nextScene)
    {
        if (string.IsNullOrEmpty(nextScene)) nextScene = B.mainScene;
        if (story == null || story.IsEmpty || string.IsNullOrEmpty(B.storyScene))
        {
            Clear();
            SceneManager.LoadScene(nextScene);
            return;
        }
        Pending = story;
        NextScene = nextScene;
        SceneManager.LoadScene(B.storyScene);
    }

    public static void Clear()
    {
        Pending = null;
        NextScene = null;
    }

    // 게임 시작하기
    public static void PlayIntro() => Play(DB.intro, B.mainScene);

    // 스토리 노드: 이번 라운드 스토리를 보고 '봤음' 기록
    public static void PlayStoryNode()
    {
        var gm = GameManager.Ensure();
        int round = gm.roundNumber;
        if (!gm.run.storyNodesSeen.Contains(round)) gm.run.storyNodesSeen.Add(round);
        Play(DB.StoryNodeOf(round), B.mainScene);
    }

    // 잡몹 / 보스 처치
    public static void PlayVictory(CharacterStatsSO enemy) => Play(DB.VictoryOf(enemy), B.mainScene);

    // 스토리 노드를 전부 봤는지 (데이터에 있는 라운드 수 기준)
    public static bool AllStoryNodesSeen
    {
        get
        {
            var seen = GameManager.Ensure().run.storyNodesSeen;
            int count = DB.storyNodes.Count;
            if (count == 0) return true;
            for (int r = 1; r <= count; r++)
                if (!seen.Contains(r)) return false;
            return true;
        }
    }

    // 최종 보스 처치(해피/노말) 또는 패배(배드). 엔딩을 고른 뒤 새 판을 준비하고, 끝나면 타이틀(또는 엔딩 씬)로
    public static void PlayEnding(bool defeated)
    {
        var story = defeated ? DB.badEnding : AllStoryNodesSeen ? DB.happyEnding : DB.normalEnding;
        Debug.Log($"<color=magenta>엔딩: {(defeated ? "배드" : AllStoryNodesSeen ? "해피" : "노말")}</color>");
        GameManager.Ensure().NewRun();
        string next = !defeated && !string.IsNullOrEmpty(B.endingScene) ? B.endingScene : B.titleScene;
        Play(story, next);
    }
}
