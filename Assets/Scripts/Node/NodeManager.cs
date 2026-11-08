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

    [Header("Line Renderer Settings")]
    [SerializeField] private LineRenderer connectionLineRenderer; // 가이드 선용 LineRenderer

    [Header("Settings")]
    [SerializeField] private GameObject battleNode;
    [SerializeField] private GameObject bossNode;
    [SerializeField] private List<GameObject> randomNode = new List<GameObject>();
    [SerializeField] private List<NodeData> randomNodeDatas = new List<NodeData>();
    [SerializeField] private FloorNodeSet[] floorNodeSets;

    [Header("Runtime")]
    [SerializeField] private NodeUI currentNode;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        NodeInit();
        if (connectionLineRenderer != null)
            connectionLineRenderer.enabled = false; // 시작할 때는 선 숨기기
    }

    private void NodeInit()
    {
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

    // --- 드래그 상호작용 관련 ---

    public void OnBeginDragNode(NodeUI node)
    {
        currentNode = node;

        if (connectionLineRenderer != null)
        {
            connectionLineRenderer.enabled = true;
            connectionLineRenderer.positionCount = 2;

            // 시작점: 드래그를 시작한 노드의 월드 위치
            connectionLineRenderer.SetPosition(0, node.transform.position);
        }
    }

    public void OnDragNode(Vector2 screenPosition)
    {
        if (connectionLineRenderer != null && currentNode != null)
        {
            // 스크린 마우스 좌표를 카메라 기준 월드 좌표로 변환 (Z값은 카메라와의 거리 고려해서 적절히 조정)
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, Mathf.Abs(Camera.main.transform.position.z)));

            // 끝점: 마우스를 따라가는 월드 위치
            connectionLineRenderer.SetPosition(1, worldPos);
        }
    }

    public void OnCancelDrag()
    {
        currentNode = null;
        if (connectionLineRenderer != null)
        {
            connectionLineRenderer.enabled = false;
        }
    }

    public NodeUI GetNodeUnderMouse(Vector2 screenPosition)
    {
        var raycastResults = new List<RaycastResult>();
        var pointerEventData = new PointerEventData(EventSystem.current) { position = screenPosition };
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);

        foreach (var result in raycastResults)
        {
            NodeUI node = result.gameObject.GetComponent<NodeUI>();
            if (node != null && node != currentNode)
            {
                return node;
            }
        }
        return null;
    }

    public bool IsValidMove(NodeUI fromNode, NodeUI targetNode)
    {
        if (fromNode.nodeData == null || targetNode.nodeData == null) return false;
        return fromNode.connectedNodes.Contains(targetNode);
    }

    public void ExecuteMoveToNode(NodeUI targetNode)
    {
        OnCancelDrag();
        Debug.Log($"이동 성공! 대상: {targetNode.name}");

        switch (targetNode.nodeData.nodeType)
        {
            case NodeType.SceneNode:
                SceneManager.LoadScene(targetNode.nodeData.nodeName);
                break;
            case NodeType.GiveEffect:
                break;
            default:
                break;
        }
    }
}