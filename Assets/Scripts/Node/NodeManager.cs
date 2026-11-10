using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    [SerializeField] private LineRenderer connectionLineRenderer; // 노드 간 연결 선을 보여줄 LineRenderer

    [Header("Settings")]
    [SerializeField] private GameObject battleNode;
    [SerializeField] private GameObject bossNode;
    [SerializeField] private List<GameObject> randomNode = new List<GameObject>();
    [SerializeField] private List<NodeData> randomNodeDatas = new List<NodeData>();
    [SerializeField] private FloorNodeSet[] floorNodeSets;

    [Header("Runtime")]
    [SerializeField] private NodeUI currentNode; // 현재 선택된(클릭된) 노드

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
            connectionLineRenderer.enabled = false; // 시작할 때는 선 숨기기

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
                {
                    nodeUI.Init(data);
                }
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

    // --- 클릭 상호작용 관련 ---

    // NodeUI에서 클릭되었을 때 호출하는 메서드
    public void OnNodeClicked(NodeUI clickedNode)
    {
        // 1. 처음 노드를 클릭했을 때 (출발지 선택)
        if (currentNode == null)
        {
            currentNode = clickedNode;
            Debug.Log($"출발지 노드 선택됨: {clickedNode.name}");

            // 선택한 노드에서부터 선을 보여주고 싶다면 활성화
            if (connectionLineRenderer != null)
            {
                connectionLineRenderer.enabled = true;
                connectionLineRenderer.positionCount = 2;
                connectionLineRenderer.SetPosition(0, currentNode.transform.position);
                connectionLineRenderer.SetPosition(1, currentNode.transform.position);
            }
        }
        // 2. 이미 노드가 선택된 상태에서 다른 노드를 클릭했을 때 (목적지 선택)
        else
        {
            // 같은 노드를 또 누르면 선택 취소
            if (currentNode == clickedNode)
            {
                CancelSelection();
                Debug.Log("노드 선택 취소됨");
                return;
            }

            // 이동 가능한 유효한 노드인지 검사
            if (IsValidMove(currentNode, clickedNode))
            {
                ExecuteMoveToNode(clickedNode);
            }
            else
            {
                Debug.LogWarning($"이동할 수 없는 경로입니다: {currentNode.name} -> {clickedNode.name}");
                // 다른 노드로 바로 출발지를 변경하고 싶다면 아래 주석 해제
                // currentNode = clickedNode;
            }
        }
    }

    // 선택 취소 및 선 숨기기
    public void CancelSelection()
    {
        currentNode = null;
        if (connectionLineRenderer != null)
        {
            connectionLineRenderer.enabled = false;
        }
    }

    public bool IsValidMove(NodeUI fromNode, NodeUI targetNode)
    {
        if (fromNode.nodeData == null || targetNode.nodeData == null) return false;
        return fromNode.connectedNodes.Contains(targetNode);
    }

    public void ExecuteMoveToNode(NodeUI targetNode)
    {
        Debug.Log($"이동 성공! 대상: {targetNode.nodeData.nodeName}");

        switch (targetNode.nodeData.nodeType)
        {
            case NodeType.SceneNode:
                SceneManager.LoadScene(targetNode.nodeData.nodeName);
                break;
            case NodeType.EffectNode:
                // 효과 처리 로직
                break;
            default:
                break;
        }

        CancelSelection();
    }
}