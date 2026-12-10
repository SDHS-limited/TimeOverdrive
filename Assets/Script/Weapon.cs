using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("연결 오브젝트")]
    [SerializeField] private Transform gunTransform;          // 실제 총 오브젝트
    [SerializeField] private Transform firePoint;         // 총구 위치
    [SerializeField] private SpriteRenderer gunRenderer;      // 총 스프라이트 렌더러
    [SerializeField] private SpriteRenderer playerRenderer;   // 플레이어 스프라이트 렌더러
    
    [SerializeField] private Vector2 gripPoint = new Vector2(0.2f, 0.375f);
    [SerializeField] private GameObject projectilePrefab;     // 발사체 프리팹
    [SerializeField] private CameraManager cameraManager;

    [Header("발사 설정")]
    [SerializeField, Min(0f)] private float fireInterval = 0.18f;

    private Vector3 handLocalPosition;
    private Collider2D[] shooterColliders;  
    private float nextShotTime;

    private Vector3 HandPosition => transform.parent != null
        ? transform.parent.TransformPoint(handLocalPosition)
        : handLocalPosition;

    private void Awake()
    {
        handLocalPosition = transform.localPosition;

        Rigidbody2D shooter = GetComponentInParent<Rigidbody2D>();
        if (shooter != null)
            shooterColliders = shooter.GetComponentsInChildren<Collider2D>();
    }

    private void LateUpdate()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;
        AimAt(mousePos);

        if (Input.GetMouseButtonDown(0))
            Shoot(mousePos);
    }

    private void AimAt(Vector3 mousePos)
    {
        Vector3 handPosition = HandPosition;

        // 1. 손에서 마우스까지 조준 방향 계산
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

    private void Shoot(Vector3 mousePos)
    {
        if (Time.time < nextShotTime)
            return;

        // firePoint가 설정되어 있으면 총구 위치, 없으면 총 중심에서 발사
        Vector3 spawnPos = firePoint != null ? firePoint.position : gunTransform.position;

        // 총구가 벽을 넘어가 있어도 벽 너머에서 탄환이 생기지 않게 한다.
        if (Projectile.HasWallBetween(HandPosition, spawnPos))
            return;

        // 이번 프레임에 이동한 총구에서 마우스를 향해 발사한다.
        Vector2 shootDir = (mousePos - spawnPos).normalized;
        float shootAngle = Mathf.Atan2(shootDir.y, shootDir.x) * Mathf.Rad2Deg;
        Quaternion shootRotation = Quaternion.Euler(0f, 0f, shootAngle);

        GameObject projectile = Instantiate(projectilePrefab, spawnPos, shootRotation);
        nextShotTime = Time.time + fireInterval;
        if (cameraManager != null)
            cameraManager.Shake();

        if (shooterColliders == null)
            return;

        // 총구가 몸에 겹쳐도 자신이 쏜 탄환에 밀리지 않게 한다.
        foreach (Collider2D projectileCollider in projectile.GetComponentsInChildren<Collider2D>())
        {
            foreach (Collider2D shooterCollider in shooterColliders)
            {
                if (shooterCollider != null)
                    Physics2D.IgnoreCollision(projectileCollider, shooterCollider);
            }
        }
    }
}
