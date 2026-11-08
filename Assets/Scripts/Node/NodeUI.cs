using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class NodeUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Data")]
    public NodeData nodeData;

    [Header("Settings")]
    public List<NodeUI> connectedNodes = new List<NodeUI>();

    [Header("UI Components")]
    private Image nodeIconImage;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 originalPosition;
    private Canvas canvas;

    private void Awake()
    {
        nodeIconImage = GetComponent<Image>();
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (nodeData != null)
            Init(nodeData);
    }

    public void Init(NodeData data)
    {
        nodeData = data;
        if (nodeIconImage != null && nodeData.nodeIcon != null)
        {
            nodeIconImage.sprite = nodeData.nodeIcon;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalPosition = rectTransform.anchoredPosition;

        // 드래그 중 마우스 레이캐스트 방해 방지
        canvasGroup.blocksRaycasts = false;

        // NodeManager에 드래그 시작 알림
        if (NodeManager.Instance != null)
        {
            NodeManager.Instance.OnBeginDragNode(this);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        // NodeManager에 마우스 위치 전달 (가이드 선 갱신용)
        if (NodeManager.Instance != null)
        {
            NodeManager.Instance.OnDragNode(eventData.position);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        if (NodeManager.Instance == null) return;

        // 드래그가 끝났을 때 마우스 위치에 있는 대상 노드 검사
        NodeUI targetNode = NodeManager.Instance.GetNodeUnderMouse(eventData.position);

        if (targetNode != null && NodeManager.Instance.IsValidMove(this, targetNode))
        {
            // 유효한 이동인 경우: 목적지 노드로 확정
            NodeManager.Instance.ExecuteMoveToNode(targetNode);
        }
        else
        {
            // 유효하지 않거나 빈 곳에 놓은 경우: 원래 자리로 복구
            rectTransform.anchoredPosition = originalPosition;
            NodeManager.Instance.OnCancelDrag();
        }
    }
}