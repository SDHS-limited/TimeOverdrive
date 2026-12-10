using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    [Header("체력")]
    [SerializeField, Min(1)] private int maxHealth = 12;

    [Header("대시")]
    [SerializeField, Min(0f)] private float dashSpeed = 18f;
    [SerializeField, Min(0f)] private float dashDuration = 0.13f;
    [SerializeField, Min(0f)] private float dashCooldown = 0.4f;
    [SerializeField] private SpriteRenderer afterimageSprite;
    [SerializeField] private Color afterimageColor = new(0.4f, 0.8f, 1f, 0.48f);
    [SerializeField, Min(0.01f)] private float afterimageInterval = 0.04f;
    [SerializeField, Min(0f)] private float afterimageLifetime = 0.16f;

    public int CurrentHealth { get; private set; }
    public bool IsAlive => CurrentHealth > 0;
    public Vector2 HitPosition => bodyCollider != null ? bodyCollider.bounds.center : transform.position;

    private static readonly ContactFilter2D DashFilter = new() { useTriggers = false };
    private readonly List<RaycastHit2D> dashHits = new();
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private Vector2 moveDirection;
    private Vector2 dashDirection;
    private float dashTimeLeft;
    private float nextDashTime;
    private float timeUntilAfterimage;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        if (afterimageSprite == null)
            afterimageSprite = GetComponent<SpriteRenderer>();

        if (Camera.main != null)
            Camera.main.orthographicSize = 6f;
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive || amount <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (IsAlive)
            return;

        enabled = false;
        rb.linearVelocity = Vector2.zero;
        foreach (Weapon weapon in GetComponentsInChildren<Weapon>())
            weapon.enabled = false;

        Debug.Log("플레이어 사망", this);
    }

    private void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        moveDirection = new Vector2(moveX, moveY).normalized;

        if (!Input.GetMouseButtonDown(1))
            return;

        Vector2 direction = moveDirection;
        if (direction == Vector2.zero && Camera.main != null)
            direction = (Vector2)Camera.main.ScreenToWorldPoint(Input.mousePosition) - rb.position;

        TryStartDash(direction);
    }

    private void TryStartDash(Vector2 direction)
    {
        if (dashTimeLeft > 0f || Time.time < nextDashTime || direction == Vector2.zero)
            return;

        dashDirection = direction.normalized;
        dashTimeLeft = dashDuration;
        nextDashTime = Time.time + dashCooldown;
        timeUntilAfterimage = 0f;
    }

    private void FixedUpdate()
    {
        if (dashTimeLeft <= 0f)
        {
            if (moveDirection != Vector2.zero)
                rb.MovePosition(rb.position + moveDirection * (moveSpeed * Time.fixedDeltaTime));
            return;
        }

        float stepTime = Mathf.Min(dashTimeLeft, Time.fixedDeltaTime);
        float distance = dashSpeed * stepTime;
        dashTimeLeft -= stepTime;

        // 몸의 충돌 범위를 이동 방향으로 검사하고 벽 앞에서 멈춘다.
        rb.Cast(dashDirection, DashFilter, dashHits, distance);
        foreach (RaycastHit2D hit in dashHits)
        {
            if (hit.collider is TilemapCollider2D && Vector2.Dot(dashDirection, hit.normal) < 0f)
            {
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.02f));
                dashTimeLeft = 0f;
            }
        }

        if (distance > 0.001f)
            LeaveAfterimage(stepTime);

        rb.MovePosition(rb.position + dashDirection * distance);
    }

    private void LeaveAfterimage(float stepTime)
    {
        if (afterimageSprite == null || afterimageSprite.sprite == null || afterimageLifetime <= 0f)
            return;

        if (timeUntilAfterimage <= 0f)
        {
            GameObject ghost = new GameObject("Dash Afterimage", typeof(DashAfterimage));
            ghost.GetComponent<DashAfterimage>().Initialize(afterimageSprite, afterimageColor, afterimageLifetime);
            timeUntilAfterimage = afterimageInterval;
        }

        timeUntilAfterimage -= stepTime;
    }
}
