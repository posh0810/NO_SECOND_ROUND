using UnityEngine;

public static class UILineConnector
{
    public static void DrawLine(RectTransform lineRect, Vector2 pointA, Vector2 pointB, Canvas canvas)
    {
        // 1. 두 점 사이의 거리 계산 (선의 길이)
        float distance = Vector2.Distance(pointA, pointB);

        // 2. 두 점 사이의 각도 계산 (선의 회전값)
        Vector2 direction = pointB - pointA;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // 3. 캔버스 좌표계에 맞춰 위치 및 크기 조절 (Pivot이 (0, 0.5)라고 가정)
        lineRect.anchoredPosition = pointA;
        lineRect.sizeDelta = new Vector2(distance, 4f); // 4f는 선의 두께 (원하면 조절 가능)

        // 4. 회전 적용
        lineRect.localRotation = Quaternion.Euler(0, 0, angle);
    }
}