using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public struct FloorNodeSet
{
    public NodeData bossNodeData;
    public NodeData battleNodeData;
}

public class NodeManager : MonoBehaviour
{
    public static NodeManager Instance;

    [Header("Line Renderer Settings")]
    [SerializeField] private LineRenderer connectionLineRenderer;

    [Header("Settings")]
    [SerializeField] private GameObject battleNode;
    [SerializeField] private GameObject bossNode;
    [SerializeField] private List<GameObject> randomNode = new List<GameObject>();
    [SerializeField] private List<NodeData> randomNodeDatas = new List<NodeData>();
    [Tooltip("라운드(층)별 보스/잡몹 노드. 1층 = 0번")]
    [SerializeField] private FloorNodeSet[] floorNodeSets;

    [Header("Runtime")]
    [Tooltip("플레이어가 현재 서 있는 노드")]
    [SerializeField] private NodeUI currentNode;
    [Tooltip("이동하려고 선택한 노드 (한 번 더 누르면 이동)")]
    [SerializeField] private NodeUI selectedNode;

    [Header("Debug")]
    [SerializeField] private bool update = false;

    // UI 연결용
    public event Action<NodeUI> CurrentNodeChanged;
    public event Action<NodeUI> NodeSelected;
    public NodeUI CurrentNode => currentNode;
    public NodeUI SelectedNode => selectedNode;

    private List<NodeUI> allNodes = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        GameManager.Ensure();
        if (connectionLineRenderer != null)
            connectionLineRenderer.enabled = false;

        allNodes = FindObjectsByType<NodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();

        NodeInit();
        ApplyRandomLayout();

        currentNode = allNodes.FirstOrDefault(n => n.nodeIndex == GameManager.Instance.CurrentNodeIndex)
                      ?? allNodes.FirstOrDefault(n => n.nodeIndex == 0);
        selectedNode = null;
        CurrentNodeChanged?.Invoke(currentNode);
    }

    private void Update()
    {
        if (update)
        {
            update = false;
            NodeInit();
        }
    }

    private FloorNodeSet CurrentFloor
    {
        get
        {
            int i = Mathf.Clamp(GameManager.Instance.roundNumber - 1, 0, floorNodeSets.Length - 1);
            return floorNodeSets[i];
        }
    }

    private void NodeInit()
    {
        if (floorNodeSets == null || floorNodeSets.Length == 0) return;
        bossNode.GetComponent<NodeUI>().Init(CurrentFloor.bossNodeData);
        battleNode.GetComponent<NodeUI>().Init(CurrentFloor.battleNodeData);
    }

    // 랜덤 노드 배치 — 라운드마다 한 번 섞고, 메인 씬에 다시 와도 같은 배치 유지
    private void ApplyRandomLayout()
    {
        var gm = GameManager.Instance;
        if (gm.randomNodeLayout.Count != randomNode.Count)
        {
            var pool = new List<NodeData>(randomNodeDatas);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            gm.randomNodeLayout.Clear();
            for (int i = 0; i < randomNode.Count; i++)
                gm.randomNodeLayout.Add(pool.Count > 0 ? pool[i % pool.Count] : null);
        }

        for (int i = 0; i < randomNode.Count; i++)
        {
            var data = gm.randomNodeLayout[i];
            if (data != null) randomNode[i].GetComponent<NodeUI>().Init(data);
        }
    }

    // 노드 클릭: 연결된 노드면 선택(선 표시), 같은 노드를 한 번 더 누르면 이동
    public void OnNodeClicked(NodeUI clickedNode)
    {
        if (clickedNode == null || clickedNode == currentNode) return;

        if (!IsValidMove(currentNode, clickedNode))
        {
            Debug.LogWarning($"이동할 수 없는 노드입니다: {currentNode?.name} -> {clickedNode.name}");
            return;
        }

        if (selectedNode == clickedNode)
        {
            ExecuteMoveToNode(clickedNode);
            return;
        }

        selectedNode = clickedNode;
        Debug.Log($"노드 선택: {clickedNode.nodeData?.nodeName} (한 번 더 누르면 이동)");
        DrawConnection(currentNode, clickedNode);
        NodeSelected?.Invoke(clickedNode);
    }

    private void DrawConnection(NodeUI from, NodeUI to)
    {
        if (connectionLineRenderer == null || from == null || to == null) return;
        connectionLineRenderer.enabled = true;
        connectionLineRenderer.positionCount = 2;
        connectionLineRenderer.SetPosition(0, from.transform.position);
        connectionLineRenderer.SetPosition(1, to.transform.position);
    }

    public void CancelSelection()
    {
        selectedNode = null;
        if (connectionLineRenderer != null)
            connectionLineRenderer.enabled = false;
    }

    // 현재 노드와 연결된 노드만 이동 가능 (선택받지 못한 갈래는 이동 불가)
    public bool IsValidMove(NodeUI fromNode, NodeUI targetNode)
    {
        if (fromNode == null || targetNode == null) return false;
        if (fromNode.nodeData == null || targetNode.nodeData == null) return false;
        return fromNode.connectedNodes.Contains(targetNode);
    }

    public bool CanMoveTo(NodeUI node) => IsValidMove(currentNode, node);

    public void ExecuteMoveToNode(NodeUI targetNode)
    {
        var gm = GameManager.Instance;
        Debug.Log($"노드 이동: {targetNode.nodeData.nodeName} ({targetNode.nodeData.nodeType})");
        gm.nodeHistory.Add(targetNode.nodeIndex);
        CancelSelection();

        switch (targetNode.nodeData.nodeType)
        {
            case NodeType.SceneNode:
                // 스토리 노드: 이번 라운드 스토리를 보여주고 '봤음' 기록
                if (targetNode.nodeData.nodeName == GameBalance.Instance.storyScene) StoryFlow.PlayStoryNode();
                else SceneManager.LoadScene(targetNode.nodeData.nodeName);
                break;

            case NodeType.BattleNode:
                if (targetNode.nodeData is BattleNodeData battleData && battleData.enemyData != null)
                    gm.StartBattle(battleData.enemyData);
                else
                {
                    Debug.LogWarning($"{targetNode.nodeData.name}에 적 데이터가 없습니다. 기본 적으로 전투합니다.");
                    gm.StartBattle(null);
                }
                break;

            case NodeType.EffectNode:
                ApplyEffectNode(targetNode.nodeData as EffectNodeData);
                currentNode = targetNode;
                CurrentNodeChanged?.Invoke(currentNode);
                break;
        }
    }

    private void ApplyEffectNode(EffectNodeData data)
    {
        var gm = GameManager.Instance;
        if (data == null) { gm.HealPlayerPercent(GameBalance.Instance.healNodePercent); return; }

        // amount는 % 단위 (25 = 25%). 0이면 기본값
        float percent = data.amount > 0 ? data.amount / 100f : GameBalance.Instance.healNodePercent;
        switch (data.effectType)
        {
            case EffectType.Heal:
                gm.HealPlayerPercent(percent);
                break;
            case EffectType.Damage:
                gm.PlayerCurrentHp = gm.PlayerCurrentHp - gm.PlayerMaxHp * percent;
                Debug.Log($"<color=red>플레이어 체력 {percent * 100f:F0}% 감소</color>");
                break;
        }
    }
}
