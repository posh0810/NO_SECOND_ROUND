using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 전투 씬에서 현재 싸우는 적의 그림만 켜서 플레이어 반대편(왼쪽)에 세움
// Canvas 안의 그룹(Cat / ELF / Final / Enemy) 아래 오브젝트를 적 데이터의 actionGroup / actionIdle로 찾음
// 그룹 안에 actionIdle 이름이 없으면 보스는 그룹의 "Idle" 오브젝트를 사용
public class EnemyStageUI : MonoBehaviour
{
    [SerializeField] private BattleManager battleManager;
    [Tooltip("적 그룹들이 들어 있는 Canvas")]
    [SerializeField] private RectTransform canvas;
    [Tooltip("시작할 때 전부 끌 적 그룹 이름")]
    [SerializeField] private string[] enemyGroups = { "Cat", "ELF", "Final", "Enemy" };
    [Tooltip("적 데이터의 battleBackground로 바꿀 배경 이미지 (Canvas/Background)")]
    [SerializeField] private UnityEngine.UI.Image background;

    [Header("=== 배치 (Canvas 중심 기준) ===")]
    [Tooltip("첫 번째 적의 발 위치 (그림 아래쪽 가운데). 크기가 다른 그림도 같은 바닥에 섬")]
    [SerializeField] private Vector2 stagePosition = new(-430f, -17f);
    [Tooltip("적이 여럿일 때(쌍둥이 등) 다음 적까지 간격")]
    [SerializeField] private Vector2 spacing = new(-280f, 0f);
    [Tooltip("적 그림을 좌우 반전")]
    [SerializeField] private bool flip = false;
    [Tooltip("그림 크기 배율")]
    [SerializeField] private float scale = 1.3f;

    private readonly Dictionary<EnemyController, GameObject> shown = new();

    private IEnumerator Start()
    {
        HideAll();
        // BattleManager.Start에서 적 구성이 끝난 뒤 배치
        yield return null;
        Show();
    }

    private void HideAll()
    {
        if (canvas == null) return;
        foreach (var g in enemyGroups)
        {
            var group = canvas.Find(g);
            if (group == null) continue;
            foreach (var t in group.GetComponentsInChildren<Transform>(true))
                if (t != group && t.GetComponent<UnityEngine.UI.Graphic>()) t.gameObject.SetActive(false);
        }
    }

    private void Show()
    {
        if (battleManager == null || canvas == null) return;

        // 상대(첫 번째 적)에 맞는 배경
        var first = battleManager.Enemies.Count > 0 ? battleManager.Enemies[0] : null;
        var bg = first != null && first.StatsData != null ? first.StatsData.battleBackground : null;
        if (background && bg) background.sprite = bg;

        int i = 0;
        foreach (var e in battleManager.Enemies)
        {
            if (e == null || e.IsDead) continue;
            var go = Find(e);
            if (go == null)
            {
                Debug.LogWarning($"[EnemyStageUI] {e.CharacterName}의 그림을 찾지 못했습니다. (그룹 '{e.StatsData?.actionGroup}', 대기 '{e.StatsData?.actionIdle}')");
                continue;
            }
            Place(go, stagePosition + spacing * i++);
            shown[e] = go;
            e.HpChanged += OnHpChanged;
        }
    }

    private GameObject Find(EnemyController e)
    {
        var d = e.StatsData;
        if (d == null || string.IsNullOrEmpty(d.actionGroup)) return null;
        var group = canvas.Find(d.actionGroup);
        if (group == null) return null;
        Transform t = string.IsNullOrEmpty(d.actionIdle) ? null : group.Find(d.actionIdle);
        if (t == null && e.IsBoss) t = group.Find("Idle");
        return t ? t.gameObject : null;
    }

    private void Place(GameObject go, Vector2 canvasPos)
    {
        // 부모 그룹이 꺼져 있으면 켬
        for (var p = go.transform.parent; p != null && p != canvas; p = p.parent)
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);

        var rt = (RectTransform)go.transform;
        var s = rt.localScale;
        float sx = Mathf.Abs(s.x) * scale, sy = Mathf.Abs(s.y) * scale;
        rt.localScale = new Vector3(flip ? -sx : sx, sy, s.z);
        // 발 위치 + (그림 높이 × pivot) 에 pivot을 둠
        var pivotPos = canvasPos + new Vector2(0f, rt.rect.height * sy * rt.pivot.y);
        rt.position = canvas.TransformPoint(pivotPos);
        go.SetActive(true);
    }

    private void OnHpChanged(BattleCharacter c)
    {
        if (c is EnemyController e && c.IsDead && shown.TryGetValue(e, out var go) && go) go.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var e in shown.Keys) if (e) e.HpChanged -= OnHpChanged;
    }
}
