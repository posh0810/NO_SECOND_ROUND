using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 노드 지도 표시
// - 노드 사이 연결선 (지나온 길 / 갈 수 있는 길 / 그 외)
// - 현재 위치 마커 (플레이어 초상화)
// - 노드 상태: 현재 / 이동 가능(깜빡임) / 지나옴(어둡게) / 갈 수 없음(흐리게)
public class NodeMapView : MonoBehaviour
{
    [Tooltip("노드들이 들어 있는 부모 (Canvas/Nodes)")]
    [SerializeField] private RectTransform nodesRoot;

    [Header("=== 현재 위치 마커 ===")]
    [SerializeField] private Sprite markerSprite;
    [SerializeField] private Vector2 markerSize = new(90f, 90f);
    [Tooltip("노드 중심 기준 마커 위치")]
    [SerializeField] private Vector2 markerOffset = new(-150f, 0f);

    [Header("=== 연결선 ===")]
    [SerializeField] private float pathWidth = 18f;
    [SerializeField] private Color pathColor = new(0.78f, 0.22f, 0.12f, 1f);       // 지나온 길
    [SerializeField] private float reachableWidth = 14f;
    [SerializeField] private Color reachableColor = new(1f, 0.82f, 0.25f, 1f);     // 갈 수 있는 길
    [SerializeField] private float otherWidth = 7f;
    [SerializeField] private Color otherColor = new(0.35f, 0.22f, 0.12f, 0.45f);   // 그 외

    [Header("=== 노드 색 ===")]
    [SerializeField] private Color visitedTint = new(0.55f, 0.5f, 0.45f, 1f);
    [SerializeField] private Color lockedTint = new(1f, 1f, 1f, 0.45f);
    [SerializeField] private Color reachableOutline = new(1f, 0.82f, 0.25f, 1f);
    [SerializeField] private Color selectedOutline = new(1f, 0.4f, 0.15f, 1f);

    [Header("=== 크기 / 깜빡임 ===")]
    [SerializeField] private float currentScale = 1.12f;
    [SerializeField] private float selectedScale = 1.18f;
    [SerializeField] private float pulseAmount = 0.06f;
    [SerializeField] private float pulseSpeed = 4f;

    private enum State { Current, Reachable, Visited, Locked }

    private readonly Dictionary<NodeUI, Vector3> baseScale = new();
    private readonly Dictionary<NodeUI, State> states = new();
    private readonly List<(NodeUI a, NodeUI b, Image line)> lines = new();
    private List<NodeUI> nodes = new();
    private RectTransform linesRoot;
    private RectTransform marker;

    private NodeManager NM => NodeManager.Instance;

    private IEnumerator Start()
    {
        if (nodesRoot == null) yield break;
        nodes = nodesRoot.GetComponentsInChildren<NodeUI>(true).ToList();
        foreach (var n in nodes) baseScale[n] = n.transform.localScale;
        BuildLines();
        BuildMarker();

        // NodeManager.Start에서 현재 노드가 정해진 뒤
        yield return null;
        if (NM != null)
        {
            NM.CurrentNodeChanged += _ => Refresh();
            NM.NodeSelected += _ => Refresh();
        }
        Refresh();
    }

    private void BuildLines()
    {
        var go = new GameObject("NodeLines", typeof(RectTransform));
        linesRoot = (RectTransform)go.transform;
        linesRoot.SetParent(nodesRoot, false);
        linesRoot.anchorMin = linesRoot.anchorMax = new Vector2(0.5f, 0.5f);
        linesRoot.sizeDelta = Vector2.zero;
        linesRoot.SetAsFirstSibling(); // 노드보다 뒤에 그림

        foreach (var a in nodes)
            foreach (var b in a.connectedNodes)
            {
                if (b == null) continue;
                var l = new GameObject($"Line_{a.nodeIndex}_{b.nodeIndex}", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)l.transform;
                rt.SetParent(linesRoot, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                var img = l.GetComponent<Image>();
                img.raycastTarget = false;
                lines.Add((a, b, img));
            }
    }

    private void BuildMarker()
    {
        var go = new GameObject("CurrentMarker", typeof(RectTransform), typeof(Image));
        marker = (RectTransform)go.transform;
        marker.SetParent(nodesRoot, false);
        marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = markerSize;
        var img = go.GetComponent<Image>();
        img.sprite = markerSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        marker.SetAsLastSibling();
        go.SetActive(false);
    }

    // ───────── 갱신 ─────────

    public void Refresh()
    {
        var gm = GameManager.Instance;
        var current = NM ? NM.CurrentNode : null;
        var selected = NM ? NM.SelectedNode : null;
        var history = gm ? gm.nodeHistory : new List<int>();
        var visited = new HashSet<int>(history);

        // 노드 상태
        foreach (var n in nodes)
        {
            State s = n == current ? State.Current
                : NM != null && NM.CanMoveTo(n) ? State.Reachable
                : visited.Contains(n.nodeIndex) ? State.Visited
                : State.Locked;
            states[n] = s;

            var img = n.GetComponent<Image>();
            if (img) img.color = s switch { State.Visited => visitedTint, State.Locked => lockedTint, _ => Color.white };

            var outline = n.GetComponent<Outline>();
            bool wantOutline = s == State.Reachable;
            if (wantOutline && outline == null) outline = n.gameObject.AddComponent<Outline>();
            if (outline)
            {
                outline.enabled = wantOutline;
                bool sel = n == selected;
                outline.effectColor = sel ? selectedOutline : reachableOutline;
                outline.effectDistance = sel ? new Vector2(6f, -6f) : new Vector2(4f, -4f);
            }
            n.transform.localScale = baseScale[n] * (s == State.Current ? currentScale : n == selected ? selectedScale : 1f);
        }

        // 연결선: 기록에서 연속된 두 노드 = 지나온 길
        var traveled = new HashSet<(int, int)>();
        for (int i = 1; i < history.Count; i++) traveled.Add((history[i - 1], history[i]));

        foreach (var (a, b, img) in lines)
        {
            var rt = img.rectTransform;
            Vector2 pa = nodesRoot.InverseTransformPoint(a.transform.position);
            Vector2 pb = nodesRoot.InverseTransformPoint(b.transform.position);
            var d = pb - pa;
            rt.anchoredPosition = pa;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);

            bool isPath = traveled.Contains((a.nodeIndex, b.nodeIndex));
            bool isNext = a == current && states.TryGetValue(b, out var sb) && sb == State.Reachable;
            float w = isPath ? pathWidth : isNext ? reachableWidth : otherWidth;
            rt.sizeDelta = new Vector2(d.magnitude, w);
            img.color = isPath ? pathColor : isNext ? reachableColor : otherColor;
        }

        // 현재 위치 마커
        if (marker)
        {
            marker.gameObject.SetActive(current != null && markerSprite != null);
            if (current) marker.anchoredPosition = (Vector2)nodesRoot.InverseTransformPoint(current.transform.position) + markerOffset;
        }
    }

    // 이동 가능한 노드 깜빡임 (크기)
    private void Update()
    {
        if (states.Count == 0) return;
        var selected = NM ? NM.SelectedNode : null;
        float k = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * 0.5f * pulseAmount + 0.5f * pulseAmount;
        foreach (var n in nodes)
        {
            if (!states.TryGetValue(n, out var s) || s != State.Reachable || n == selected) continue;
            n.transform.localScale = baseScale[n] * k;
        }
        // 갈 수 있는 길도 은은하게 깜빡
        float a = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
        foreach (var (from, to, img) in lines)
            if (from == NM?.CurrentNode && states.TryGetValue(to, out var s) && s == State.Reachable)
            {
                var c = reachableColor; c.a *= a; img.color = c;
            }
    }
}
