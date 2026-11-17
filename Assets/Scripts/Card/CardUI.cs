using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;

public class CardUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image cardImage;
    [SerializeField] private GameObject highlightImage;
    [SerializeField] private float hoverLift = 40f;

    public CardData CardData { get; private set; }

    private RectTransform rt;
    private Vector2 basePos;
    private float baseRot;
    private bool isHovered;

    [Header("Debug")]
    [SerializeField] private bool update = false;

    private void Awake() => rt = GetComponent<RectTransform>();

    private void Update()
    {
        if (!update) return;
        update = false;
        SetCard(CardData);
    }

    public void SetCard(CardData data)
    {
        CardData = data;
        if (cardNameText) cardNameText.text = data.cardName;
        if (descriptionText) descriptionText.text = data.description;
        if (cardImage) cardImage.sprite = data.cardArt;
        SetSelected(false);
    }

    public void SetBaseTransform(Vector2 pos, float rot)
    {
        basePos = pos;
        baseRot = rot;
        Vector2 target = isHovered ? pos + Vector2.up * hoverLift : pos;
        rt.DOKill();
        rt.DOAnchorPos(target, 0.2f).SetEase(Ease.OutQuart);
        rt.DOLocalRotate(new Vector3(0f, 0f, rot), 0.2f).SetEase(Ease.OutQuart);
    }

    public void AnimateDraw(Vector2 fromPos)
    {
        rt.anchoredPosition = fromPos;
        rt.localEulerAngles = Vector3.zero;
        rt.DOKill();
        rt.DOAnchorPos(basePos, 0.35f).SetEase(Ease.OutQuart);
        rt.DOLocalRotate(new Vector3(0f, 0f, baseRot), 0.35f).SetEase(Ease.OutQuart);
    }

    public void SetSelected(bool selected)
    {
        if (highlightImage) highlightImage.SetActive(selected);
        if (selected) transform.SetAsLastSibling();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        transform.SetAsLastSibling();
        rt.DOKill();
        rt.DOAnchorPos(basePos + Vector2.up * hoverLift, 0.12f).SetEase(Ease.OutQuart);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        rt.DOKill();
        rt.DOAnchorPos(basePos, 0.12f).SetEase(Ease.OutQuart);
        CardPreviewUI.Instance?.Hide();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (CardData == null) return;

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            CardPreviewUI.Instance?.Show(CardData, rt);
            return;
        }

        CardHandManager.Instance.SelectCard(this);
    }

    private void OnDestroy() => rt.DOKill();
}
