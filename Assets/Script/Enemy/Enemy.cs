using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class Enemy : MonoBehaviour
{
    protected abstract int MaxHealth { get; }
    protected abstract float MoveSpeed { get; }
    protected abstract int AttackDamage { get; }
    protected abstract float AttackInterval { get; }
    protected virtual float AttackRange => 1.05f;

    public int CurrentHealth { get; private set; }

    private Rigidbody2D body;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayerController target;
    private DungeonRoom room;
    private float nextAttackTime;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        CurrentHealth = MaxHealth;
    }

    public void Initialize(PlayerController player, DungeonRoom currentRoom)
    {
        target = player;
        room = currentRoom;
    }

    private void FixedUpdate()
    {
        bool isMoving = MoveOrAttack();
        if (animator != null && animator.runtimeAnimatorController != null)
            animator.SetBool("IsMoving", isMoving);
    }

    private bool MoveOrAttack()
    {
        if (target == null || !target.IsAlive)
            return false;

        Vector2 targetPosition = target.HitPosition;
        if (room != null && !room.ContainsInterior(targetPosition))
            return false;

        if (Vector2.Distance(body.position, targetPosition) > AttackRange)
        {
            Vector2 nextPosition = Vector2.MoveTowards(body.position, targetPosition, MoveSpeed * Time.fixedDeltaTime);
            if (spriteRenderer != null && Mathf.Abs(nextPosition.x - body.position.x) > 0.001f)
                spriteRenderer.flipX = nextPosition.x < body.position.x;

            body.MovePosition(nextPosition);
            return MoveSpeed > 0f;
        }
        else if (Time.time >= nextAttackTime)
        {
            target.TakeDamage(AttackDamage);
            nextAttackTime = Time.time + AttackInterval;
        }

        return false;
    }

    public void TakeDamage(int amount)
    {
        if (CurrentHealth <= 0 || amount <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (CurrentHealth == 0)
        {
            room?.NotifyEnemyDefeated(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
