using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class NodeUI : MonoBehaviour, IPointerClickHandler
{
    [Header("Data")]
    public NodeData nodeData;

    [Header("Settings")]
    public int nodeIndex;
    public List<NodeUI> connectedNodes = new List<NodeUI>();

    [Header("UI Components")]
    private Image nodeIconImage;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Canvas canvas;

    public RectTransform RectTransform => rectTransform;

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

    // 클릭 이벤트 처리
    public void OnPointerClick(PointerEventData eventData)
    {
        if (NodeManager.Instance != null)
        {
            NodeManager.Instance.OnNodeClicked(this);
        }
    }
}