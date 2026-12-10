using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 20f;      // 총알 속도
    [SerializeField] private float lifeTime = 3f;    // 총알 자동 삭제 시간 (초)
    [SerializeField, Min(1)] private int damage = 1;

    private static readonly ContactFilter2D WallFilter = new() { useTriggers = false };
    private static readonly ContactFilter2D ShotFilter = new() { useTriggers = true };
    private static readonly List<RaycastHit2D> hits = new();
    private BoxCollider2D hitbox;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
    }

    private void Start()
    {
        // 일정 시간 후 총알 오브젝트 파괴 (메모리 관리)
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        Move(transform.right * (speed * Time.deltaTime));
    }

    private void Move(Vector3 movement)
    {
        if (movement == Vector3.zero)
            return;

        // 한 프레임에 벽이나 적을 건너뛰지 않도록 이동 구간을 검사한다.
        Collider2D target = FindFirstHit(movement);
        if (target != null)
        {
            if (target.TryGetComponent(out Enemy enemy))
                enemy.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position += movement;
    }

    private Collider2D FindFirstHit(Vector3 movement)
    {
        if (hitbox == null)
        {
            Physics2D.Linecast(transform.position, transform.position + movement, ShotFilter, hits);
        }
        else
        {
            Vector2 direction = movement;
            Vector3 scale = transform.lossyScale;
            Vector2 size = Vector2.Scale(hitbox.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            Vector2 center = transform.TransformPoint(hitbox.offset);
            Physics2D.BoxCast(center, size, transform.eulerAngles.z, direction.normalized,
                ShotFilter, hits, direction.magnitude);
        }

        Collider2D closest = null;
        float closestDistance = float.PositiveInfinity;
        foreach (RaycastHit2D hit in hits)
        {
            bool isWall = hit.collider is TilemapCollider2D;
            if (!isWall && (hit.collider == null || !hit.collider.TryGetComponent<Enemy>(out _)))
                continue;
            if (hit.distance > closestDistance || (hit.distance == closestDistance && !isWall))
                continue;

            closest = hit.collider;
            closestDistance = hit.distance;
        }

        return closest;
    }

    public static bool HasWallBetween(Vector2 from, Vector2 to)
    {
        Physics2D.Linecast(from, to, WallFilter, hits);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider is TilemapCollider2D)
                return true;
        }

        return false;
    }
}
