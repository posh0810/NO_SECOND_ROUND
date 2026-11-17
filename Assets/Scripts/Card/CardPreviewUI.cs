using TMPro;
using UnityEngine;
using DG.Tweening;

public class CardPreviewUI : MonoBehaviour
{
    public static CardPreviewUI Instance { get; private set; }

    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private float gapAboveCard = 20f;  // 카드 상단과 프리뷰 사이 간격

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        panel.gameObject.SetActive(false);
    }

    public void Show(CardData data, RectTransform cardRT)
    {
        if (data == null) return;

        if (cardNameText)    cardNameText.text    = data.cardName;
        if (descriptionText) descriptionText.text = data.description;

        // 카드 상단 바로 위에 패널 배치
        float cardTopY = cardRT.position.y + cardRT.rect.height * cardRT.lossyScale.y * 0.5f;
        panel.position = new Vector3(cardRT.position.x, cardTopY + gapAboveCard, 0f);

        panel.gameObject.SetActive(true);
        canvasGroup.DOKill();
        canvasGroup.DOFade(1f, fadeDuration).SetEase(Ease.OutQuart);
    }

    public void Hide()
    {
        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, fadeDuration)
            .SetEase(Ease.OutQuart)
            .OnComplete(() => panel.gameObject.SetActive(false));
    }
}
