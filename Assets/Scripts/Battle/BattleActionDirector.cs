using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// BattleActionScene 연출. 씬 파일은 건드리지 않고, 실행 중에 Canvas 안 오브젝트를 이름으로 찾아 켜고 끔
// BattleManager가 씬을 겹쳐 연 뒤 생성해서 사용
public class BattleActionDirector : MonoBehaviour
{
    private Transform canvas;
    private BattleManager bm;
    private GameBalance B => GameBalance.Instance;

    private GameObject playerShown;
    private readonly Dictionary<EnemyController, GameObject> enemyShown = new();

    public void Init(Scene scene, BattleManager battleManager)
    {
        bm = battleManager;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (canvas == null)
            {
                var c = root.GetComponentInChildren<Canvas>(true);
                if (c) canvas = c.transform;
            }
        }
        if (canvas == null) { Debug.LogWarning("BattleActionScene에 Canvas가 없습니다."); return; }

        // 배경을 뺀 모든 이미지 오브젝트를 끔 (그룹은 켜 둠)
        foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (t == canvas || t.name == "Background") continue;
            if (t.GetComponent<Graphic>()) t.gameObject.SetActive(false);
        }

        // 상대(첫 번째 적)에 맞는 배경
        var bgImage = canvas.Find("Background") ? canvas.Find("Background").GetComponent<Image>() : null;
        var first = bm.Enemies.Count > 0 ? bm.Enemies[0] : null;
        var data = first != null ? first.StatsData : null;
        var bg = data != null ? (data.actionBackground ? data.actionBackground : data.battleBackground) : null;
        if (bgImage && bg) bgImage.sprite = bg;

        ShowPlayer(B.playerIdleMotion);
        foreach (var e in bm.Enemies) if (!e.IsDead) ShowEnemy(e, Path(e, e.StatsData?.actionIdle));
    }

    // ───────── 오브젝트 찾기 / 켜기 ─────────

    private static string Path(EnemyController e, string child)
    {
        if (e == null || e.StatsData == null || string.IsNullOrEmpty(child)) return null;
        string group = e.StatsData.actionGroup;
        return string.IsNullOrEmpty(group) ? child : $"{group}/{child}";
    }

    private GameObject Find(string path)
    {
        if (canvas == null || string.IsNullOrEmpty(path)) return null;
        var t = canvas.Find(path);
        if (t == null) Debug.LogWarning($"[연출] BattleActionScene에서 '{path}'를 찾지 못했습니다.");
        return t ? t.gameObject : null;
    }

    private readonly Dictionary<Animator, Coroutine> oneShots = new();

    // once = true면 클립을 1회만 재생하고 마지막 프레임에서 멈춤, false면 반복 (대기 모션)
    private GameObject Activate(GameObject go, bool once)
    {
        if (go == null) return null;
        // 부모 그룹이 꺼져 있으면 켬
        for (var p = go.transform.parent; p != null && p != canvas; p = p.parent)
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
        bool wasActive = go.activeSelf;
        go.SetActive(true);

        var anim = go.GetComponent<Animator>();
        if (anim && anim.runtimeAnimatorController)
        {
            if (oneShots.TryGetValue(anim, out var co) && co != null) StopCoroutine(co);
            oneShots.Remove(anim);
            anim.speed = 1f;
            // 대기 모션이 이미 재생 중이면 처음부터 다시 틀지 않음
            if (once || !wasActive)
            {
                anim.Rebind();
                anim.Play(0, -1, 0f);
            }
            if (once) oneShots[anim] = StartCoroutine(HoldLastFrame(anim, ClipLength(anim)));
        }
        return go;
    }

    private IEnumerator HoldLastFrame(Animator anim, float length)
    {
        yield return new WaitForSeconds(length);
        if (anim == null) yield break;
        anim.Play(0, -1, 0.999f);
        anim.Update(0f);
        anim.speed = 0f;
        oneShots.Remove(anim);
    }

    private static float ClipLength(Animator anim)
        => anim && anim.runtimeAnimatorController
            ? anim.runtimeAnimatorController.animationClips.Select(c => c.length).DefaultIfEmpty(0f).Max()
            : 0f;

    private void ShowPlayer(string path, bool once = false)
    {
        var idle = Find(B.playerIdleMotion);
        var next = Find(path) ?? idle;
        if (playerShown && playerShown != next) playerShown.SetActive(false);
        playerShown = Activate(next, once && next != idle);
        PlaceOnStage(playerShown, B.playerStagePosition, B.flipPlayer, idle, backSide: -1);
    }

    private void ShowEnemy(EnemyController e, string path, bool once = false)
    {
        var idle = Find(Path(e, e.StatsData?.actionIdle));
        var next = Find(path) ?? idle;
        if (enemyShown.TryGetValue(e, out var cur) && cur && cur != next && !IsShownByOther(e, cur)) cur.SetActive(false);
        enemyShown[e] = Activate(next, once && next != idle);
        int index = Mathf.Max(0, bm.Enemies.ToList().IndexOf(e));
        PlaceOnStage(enemyShown[e], B.enemyStagePosition + B.enemyStageSpacing * index, B.flipEnemies, idle, backSide: +1);
    }

    // 씬에 흩어져 있는 오브젝트를 화면 안 무대 위치로 옮기고 방향을 맞춤 (실행 중에만, 씬 파일은 그대로)
    // 스킬/공격 이미지는 이펙트 때문에 대기 이미지보다 넓으므로, 바닥과 뒤쪽 끝(backSide: -1 왼쪽, +1 오른쪽)을
    // 대기 모습 위치에 맞춰 캐릭터가 같은 자리에 서 있도록 함
    private void PlaceOnStage(GameObject go, Vector2 canvasPos, bool flip, GameObject idle, int backSide)
    {
        if (go == null) return;
        var rt = go.transform as RectTransform;
        if (rt == null) return;

        var s = rt.localScale;
        s.x = Mathf.Abs(s.x) * (flip ? -1f : 1f);
        rt.localScale = s;

        if (!B.moveToStagePosition) return;
        rt.position = canvas.TransformPoint(canvasPos);
        rt.SetAsLastSibling();

        if (idle == null || idle == go || idle.transform is not RectTransform idleRt) return;
        var idleSize = new Vector2(idleRt.rect.width * Mathf.Abs(idleRt.localScale.x), idleRt.rect.height * Mathf.Abs(idleRt.localScale.y));
        float targetSide = canvasPos.x + backSide * idleSize.x * 0.5f;
        float targetBottom = canvasPos.y - idleSize.y * 0.5f;

        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue;
        foreach (var c in corners)
        {
            var p = canvas.InverseTransformPoint(c);
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y);
        }
        float dx = targetSide - (backSide > 0 ? maxX : minX);
        float dy = targetBottom - minY;
        rt.position += canvas.TransformVector(new Vector3(dx, dy, 0f));
    }

    // 쌍둥이처럼 같은 오브젝트를 다른 적이 보여주고 있으면 끄지 않음
    private bool IsShownByOther(EnemyController self, GameObject go)
        => enemyShown.Any(kv => kv.Key != self && kv.Value == go);

    private string GetPath(Transform t)
    {
        var parts = new List<string>();
        for (var p = t; p != null && p != canvas; p = p.parent) parts.Insert(0, p.name);
        return string.Join("/", parts);
    }

    // 애니메이션이 있으면 클립 1회 길이, 정지 이미지(피격 그림 등)면 최소 표시 시간
    private float Duration(GameObject go)
    {
        var anim = go ? go.GetComponent<Animator>() : null;
        float len = ClipLength(anim);
        return len > 0f ? len : B.actionMotionMinSeconds;
    }

    private void BackToIdle()
    {
        ShowPlayer(B.playerIdleMotion);
        foreach (var e in bm.Enemies.ToList())
        {
            if (e.IsDead)
            {
                if (enemyShown.TryGetValue(e, out var go) && go && !IsShownByOther(e, go)) go.SetActive(false);
                enemyShown[e] = null;
            }
            else ShowEnemy(e, Path(e, e.StatsData?.actionIdle));
        }
    }

    // ───────── 연출 ─────────

    // 플레이어 카드: 플레이어 모션, 대상은 피격(공격 카드) 또는 공격 모션(방어 카드). 중간에 효과 적용
    public IEnumerator PlayPlayerCard(CardData card, EnemyController target, Action apply)
    {
        ShowPlayer(B.PlayerMotionPath(card.playerAnim), once: true);
        BattleSfx.CardUse(card);
        float dur = Duration(playerShown);

        if (target && !target.IsDead)
        {
            bool defensive = card.IsDefensive;
            string reaction = defensive ? target.StatsData?.actionAttack : target.StatsData?.actionHit;
            if (defensive && string.IsNullOrEmpty(reaction) && target.Boss)
                reaction = target.Boss.skills.FirstOrDefault(s => s && !string.IsNullOrEmpty(s.actionMotion))?.actionMotion;
            if (!string.IsNullOrEmpty(reaction))
            {
                ShowEnemy(target, Path(target, reaction), once: true);
                dur = Mathf.Max(dur, Duration(enemyShown.TryGetValue(target, out var r) ? r : null));
            }
        }

        yield return new WaitForSeconds(dur * 0.5f);
        BattleSfx.CardHit(card);
        apply?.Invoke();
        yield return new WaitForSeconds(dur * 0.5f);
        BackToIdle();
    }

    // 적 행동: 사용한 스킬 모션, 플레이어는 결과에 따라 피격/방어/회피
    public IEnumerator PlayEnemyAction(EnemyController e, BossSkillSO skill, HitReaction reaction)
    {
        string motion = skill != null && !string.IsNullOrEmpty(skill.actionMotion) ? skill.actionMotion : e.StatsData?.actionAttack;
        ShowEnemy(e, Path(e, motion), once: true);
        float dur = Duration(enemyShown.TryGetValue(e, out var go) ? go : null);

        var playerMotion = reaction switch
        {
            HitReaction.Hit => B.PlayerMotionPath(PlayerAnim.Hit),
            HitReaction.Guard => B.PlayerMotionPath(PlayerAnim.Defense),
            HitReaction.Evade => B.PlayerMotionPath(PlayerAnim.Dodge),
            _ => B.playerIdleMotion,
        };
        ShowPlayer(playerMotion, once: reaction != HitReaction.None);
        BattleSfx.EnemyUse(e, skill);

        // 모션 중간에 맞는 소리 (회피했으면 회피음)
        yield return new WaitForSeconds(dur * 0.5f);
        BattleSfx.EnemyResult(e, skill, reaction);
        yield return new WaitForSeconds(dur * 0.5f);
        BackToIdle();
    }
}
