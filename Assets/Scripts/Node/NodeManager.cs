using System;
using System.Collections.Generic;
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

    private bool isInitialized = false;

    [Header("Line Renderer Settings")]
    [SerializeField] private LineRenderer connectionLineRenderer;

    [Header("Settings")]
    [SerializeField] private GameObject battleNode;
    [SerializeField] private GameObject bossNode;
    [SerializeField] private List<GameObject> randomNode = new List<GameObject>();
    [SerializeField] private List<NodeData> randomNodeDatas = new List<NodeData>();
    [SerializeField] private FloorNodeSet[] floorNodeSets;

    [Header("Runtime")]
    [SerializeField] private NodeUI currentNode;

    [Header("Debug")]
    [SerializeField] private bool update = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (connectionLineRenderer != null)
            connectionLineRenderer.enabled = false;

        NodeInit();

        if (!isInitialized)
        {
            isInitialized = true;
            for (int i = 0; i < randomNode.Count; i++)
            {
                int randomInt = UnityEngine.Random.Range(0, randomNode.Count - 1);
                if (randomInt == i) continue;

                NodeData temp = randomNodeDatas[i];
                randomNodeDatas[i] = randomNodeDatas[randomInt];
                randomNodeDatas[randomInt] = temp;
            }

            for (int i = 0; i < randomNode.Count; i++)
            {
                NodeData data = randomNodeDatas[i];
                NodeUI nodeUI = randomNode[i].GetComponent<NodeUI>();
                if (data != null)
                    nodeUI.Init(data);
            }
        }
    }

    private void Update()
    {
        if (update)
        {
            update = false;
            NodeInit();
        }
    }

    private void NodeInit()
    {
        NodeUI bossNodeUI = bossNode.GetComponent<NodeUI>();
        NodeUI battleNodeUI = battleNode.GetComponent<NodeUI>();

        bossNodeUI.Init(floorNodeSets[GameManager.Instance.roundNumber - 1].bossNodeData);
        battleNodeUI.Init(floorNodeSets[GameManager.Instance.roundNumber - 1].battleNodeData);
    }

    public void OnNodeClicked(NodeUI clickedNode)
    {
        if (currentNode == null)
        {
            currentNode = clickedNode;
            Debug.Log($"첫 번째 노드 선택됨: {clickedNode.name}");

            if (connectionLineRenderer != null)
            {
                connectionLineRenderer.enabled = true;
                connectionLineRenderer.positionCount = 2;
                connectionLineRenderer.SetPosition(0, currentNode.transform.position);
                connectionLineRenderer.SetPosition(1, currentNode.transform.position);
            }
        }
        else
        {
            if (currentNode == clickedNode)
            {
                CancelSelection();
                Debug.Log("노드 선택 취소됨");
                return;
            }

            if (IsValidMove(currentNode, clickedNode))
                ExecuteMoveToNode(clickedNode);
            else
                Debug.LogWarning($"이동할 수 없는 노드입니다: {currentNode.name} -> {clickedNode.name}");
        }
    }

    public void CancelSelection()
    {
        //currentNode = null;
        if (connectionLineRenderer != null)
            connectionLineRenderer.enabled = false;
    }

    public bool IsValidMove(NodeUI fromNode, NodeUI targetNode)
    {
        if (fromNode.nodeData == null || targetNode.nodeData == null) return false;
        return fromNode.connectedNodes.Contains(targetNode);
    }

    public void ExecuteMoveToNode(NodeUI targetNode)
    {
        Debug.Log($"노드 이동: {targetNode.nodeData.nodeName} ({targetNode.nodeData.nodeType})");
        GameManager.Instance.nodeHistory.Add(targetNode.nodeData.nodeID);

        switch (targetNode.nodeData.nodeType)
        {
            case NodeType.SceneNode:
                SceneManager.LoadScene(targetNode.nodeData.nodeName);
                break;
            case NodeType.BattleNode:
                if (targetNode.nodeData is BattleNodeData battleData && GameManager.Instance != null)
                    GameManager.Instance.pendingEnemy = battleData.enemyData;
                SceneManager.LoadScene("BattleScene");
                break;
            case NodeType.EffectNode:
                // 효과 처리 예정
                break;
        }

        CancelSelection();
    }
}
