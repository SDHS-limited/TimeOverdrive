using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("연결 오브젝트")]
    [SerializeField] private Transform gunTransform;          // 실제 총 오브젝트
    [SerializeField] private SpriteRenderer gunRenderer;      // 총 스프라이트 렌더러
    [SerializeField] private SpriteRenderer playerRenderer;   // 플레이어 스프라이트 렌더러

    [SerializeField] private Vector2 gripPoint = new Vector2(0.2f, 0.375f);

    private Vector3 handLocalPosition;

    private void Awake()
    {
        handLocalPosition = transform.localPosition;
    }

    private void LateUpdate()
    {
        Vector3 handPosition = transform.parent != null
            ? transform.parent.TransformPoint(handLocalPosition)
            : handLocalPosition;
        // 1. 마우스 월드 좌표 및 방향 계산
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;

        Vector2 direction = (mousePos - handPosition).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // 2. 피벗 회전
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // 3. 왼쪽/오른쪽 조준에 따른 총 상하 반전
        Vector3 localScale = gunTransform.localScale;
        float scaleY = Mathf.Abs(localScale.y);
        localScale.y = angle > 90f || angle < -90f ? -scaleY : scaleY;
        gunTransform.localScale = localScale;

        // Keep the grip on the hand as the sprite rotates and flips.
        Sprite sprite = gunRenderer.sprite;
        Vector2 gripFromPivot = (Vector2.Scale(gripPoint, sprite.rect.size) - sprite.pivot)
            / sprite.pixelsPerUnit;
        transform.position += handPosition - gunTransform.TransformPoint(gripFromPivot);

        // 4. 위/아래 조준에 따른 앞뒤 레이어 전환
        if (direction.y > 0)
        {
            gunRenderer.sortingOrder = playerRenderer.sortingOrder - 1; // 플레이어 뒤
        }
        else
        {
            gunRenderer.sortingOrder = playerRenderer.sortingOrder + 1; // 플레이어 앞
        }
    }
}
