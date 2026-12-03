using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스토리(세로 만화) 씬. StoryFlow가 넘겨준 이미지를 위에서 아래로 천천히 자동 스크롤
// 화면을 누르고 있으면 빠르게, skip 버튼은 전체 건너뛰기. 다 보면 StoryFlow.NextScene으로 이동
public class StoryUI : MonoBehaviour
{
    [Header("=== 표시 ===")]
    [Tooltip("이미지를 보여줄 영역 (RectMask2D)")]
    [SerializeField] private RectTransform viewport;
    [Tooltip("스크롤할 이미지 (위쪽 가운데 기준)")]
    [SerializeField] private Image page;
    [Tooltip("이미지 표시 너비 (높이는 비율대로)")]
    [SerializeField] private float displayWidth = 900f;

    [Header("=== 스크롤 ===")]
    [Tooltip("초당 스크롤 거리")]
    [SerializeField] private float scrollSpeed = 150f;
    [Tooltip("누르고 있을 때 배속")]
    [SerializeField] private float fastMultiplier = 5f;
    [Tooltip("스크롤 시작 전 대기 (초)")]
    [SerializeField] private float startDelay = 1f;
    [Tooltip("한 장 끝에서 대기 (초)")]
    [SerializeField] private float endDelay = 1.5f;
    [Tooltip("화면보다 짧은 이미지를 보여주는 시간 (초)")]
    [SerializeField] private float shortPageTime = 4f;

    private string nextScene;
    private bool finished;

    private void Start()
    {
        var story = StoryFlow.Pending;
        nextScene = StoryFlow.NextScene;
        StoryFlow.Clear();
        if (string.IsNullOrEmpty(nextScene)) nextScene = GameBalance.Instance.mainScene;

        if (story == null || story.IsEmpty || page == null || viewport == null) { Finish(); return; }
        if (story.bgm) SoundManager.Instance.PlayBgm(story.bgm);
        StartCoroutine(PlayAll(story));
    }

    private IEnumerator PlayAll(StoryPages story)
    {
        yield return PlayStrip(BuildStrip(story.pages.Where(p => p != null).ToList()));
        Finish();
    }

    // 이미지 여러 장(잘라 놓은 긴 만화)을 위에서 아래로 이어 붙여 한 줄로 만듦. 같은 너비로 맞춤
    private RectTransform BuildStrip(System.Collections.Generic.List<Sprite> sprites)
    {
        var strip = new GameObject("Strip", typeof(RectTransform)).GetComponent<RectTransform>();
        strip.SetParent(viewport, false);
        strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0.5f, 1f);

        float y = 0f;
        for (int i = 0; i < sprites.Count; i++)
        {
            var img = i == 0 ? page : Instantiate(page, strip);
            img.name = $"Page_{i + 1}";
            img.sprite = sprites[i];
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.SetParent(strip, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            float h = displayWidth * sprites[i].rect.height / sprites[i].rect.width;
            rt.sizeDelta = new Vector2(displayWidth, h);
            rt.anchoredPosition = new Vector2(0f, -y);
            y += h;
        }
        strip.sizeDelta = new Vector2(displayWidth, y);
        return strip;
    }

    private IEnumerator PlayStrip(RectTransform rt)
    {
        float h = rt.sizeDelta.y;
        float view = viewport.rect.height;
        if (h <= view)
        {
            // 화면보다 짧으면 가운데에 두고 잠시 보여줌
            rt.anchoredPosition = new Vector2(0f, -(view - h) * 0.5f);
            yield return Wait(shortPageTime);
            yield break;
        }

        // 위쪽부터 시작해서 아래 끝이 화면 아래에 닿을 때까지 위로 올림
        float y = 0f, end = h - view;
        rt.anchoredPosition = new Vector2(0f, y);
        yield return Wait(startDelay);
        while (y < end)
        {
            y = Mathf.Min(end, y + scrollSpeed * (Held ? fastMultiplier : 1f) * Time.unscaledDeltaTime);
            rt.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
        yield return Wait(endDelay);
    }

    // 누르고 있으면 대기 시간도 빨리 지나감
    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime * (Held ? fastMultiplier : 1f);
            yield return null;
        }
    }

    private static bool Held =>
        (Mouse.current != null && Mouse.current.leftButton.isPressed)
        || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);

    // skip 버튼: 스토리 전체 건너뛰기
    public void OnClickNext() => Finish();
    public void OnClickFinish() => Finish();

    private void Finish()
    {
        if (finished) return;
        finished = true;
        SceneManager.LoadScene(nextScene);
    }
}
