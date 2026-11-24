using System.Collections;
using UnityEngine;

// 플레이어 모션 종류 — Animator Controller의 Trigger 이름과 동일해야 함
public enum PlayerAnim
{
    None,
    Punch,
    HighKick,
    Dash,
    Charge,
    Defense,
    Dodge,
    Hit,
}

// 플레이어 Animator에 Trigger를 보내 모션을 재생. 모션이 끝나면 컨트롤러가 Idle로 복귀
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("연속 모션(회피 → 반격 하이킥) 사이 간격(초)")]
    [SerializeField] private float sequenceDelay = 0.35f;

    private Coroutine sequence;

    private void Reset() => animator = GetComponent<Animator>();
    private void Awake() { if (animator == null) animator = GetComponent<Animator>(); }

    public void Play(PlayerAnim anim)
    {
        if (anim == PlayerAnim.None || animator == null) return;
        if (sequence != null) { StopCoroutine(sequence); sequence = null; }
        Fire(anim);
    }

    // 여러 모션을 순서대로 재생 (예: Dodge → HighKick)
    public void PlaySequence(params PlayerAnim[] anims)
    {
        if (animator == null || anims == null || anims.Length == 0) return;
        if (sequence != null) StopCoroutine(sequence);
        sequence = StartCoroutine(SequenceRoutine(anims));
    }

    private IEnumerator SequenceRoutine(PlayerAnim[] anims)
    {
        for (int i = 0; i < anims.Length; i++)
        {
            Fire(anims[i]);
            if (i < anims.Length - 1) yield return new WaitForSeconds(sequenceDelay);
        }
        sequence = null;
    }

    private void Fire(PlayerAnim anim)
    {
        if (anim == PlayerAnim.None) return;
        // 이전에 걸려 있던 트리거가 남아 다음 모션이 꼬이지 않도록 초기화
        foreach (PlayerAnim a in System.Enum.GetValues(typeof(PlayerAnim)))
            if (a != PlayerAnim.None) animator.ResetTrigger(a.ToString());
        animator.SetTrigger(anim.ToString());
    }
}
