using UnityEngine;

public class Enemy : MovingObject
{
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float chaseStopDistance = 0.1f;
    [SerializeField] private float jumpTriggerHeight = 0.5f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float jumpInterval = 1f;
    [SerializeField] private float riseGravity = 20f;
    [SerializeField] private float fallGravity = 80f;
    [SerializeField] private float fallStartSpeed = 5f;
    [SerializeField] private float groundCheckHeight = 0.1f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask attackLayer;
    [SerializeField] private float patrolMoveDuration = 2f;
    [SerializeField] private float patrolWaitDuration = 1.5f;
    [SerializeField] private float edgeCheckOffsetX = 0.1f;
    [SerializeField] private float edgeCheckDistance = 0.3f;

    private Player targetPlayer;
    private KillEffectController killEffectController;
    private bool isGrounded;
    private bool isPatrollingMove = true;
    private float patrolTimer;
    private float jumpCooldownTimer;
    private int patrolDirection = 1;

    protected override void Awake()
    {
        base.Awake();
        targetPlayer = FindFirstObjectByType<Player>();
        killEffectController = FindFirstObjectByType<KillEffectController>();
        patrolTimer = patrolMoveDuration;
    }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        base.OnCollisionEnter2D(collision);
        HandleAttackLayerCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleAttackLayerCollision(collision);
    }

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        base.OnTriggerEnter2D(other);
        HandleAttackLayerTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleAttackLayerTrigger(other);
    }

    private void HandleAttackLayerCollision(Collision2D collision)
    {
        if (IsInLayerMask(collision.gameObject.layer, attackLayer))
        {
            Vector2 hitPoint = collision.GetContact(0).point;
            TakeDamage(contactDamage, hitPoint);
        }
    }

    private void HandleAttackLayerTrigger(Collider2D other)
    {
        if (IsInLayerMask(other.gameObject.layer, attackLayer))
        {
            Vector2 hitPoint = other.ClosestPoint(col.bounds.center);
            TakeDamage(contactDamage, hitPoint);
        }
    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            return;
        }

        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.fixedDeltaTime;
        }

        CheckGround();
        bool shouldJump = false;

        if (!isKnockedBack)
        {
            float horizontalInput = 0f;

            if (!isControlDisabled)
            {
                if (!targetPlayer.IsDead && IsPlayerInRange())
                {
                    float offsetX = targetPlayer.transform.position.x - transform.position.x;

                    if (Mathf.Abs(offsetX) > chaseStopDistance)
                    {
                        horizontalInput = offsetX > 0f ? 1f : -1f;
                    }

                    if (targetPlayer.Col.bounds.center.y > col.bounds.center.y + jumpTriggerHeight)
                    {
                        shouldJump = true;
                    }
                }
                else
                {
                    horizontalInput = UpdatePatrol();
                }
            }

            Move(horizontalInput);
        }

        ApplyGravity();

        if (shouldJump && isGrounded && rb.linearVelocity.y <= 0.01f && jumpCooldownTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpCooldownTimer = jumpInterval;
        }
    }

    private void CheckGround()
    {
        Vector2 boxCenter = new Vector2(col.bounds.center.x, col.bounds.min.y);
        Vector2 boxSize = new Vector2(col.bounds.size.x * 0.9f, groundCheckHeight);
        isGrounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
    }

    private bool IsPlayerInRange()
    {
        return Vector2.Distance(col.bounds.center, targetPlayer.Col.bounds.center) <= detectionRange;
    }

    private float UpdatePatrol()
    {
        patrolTimer -= Time.fixedDeltaTime;

        if (isPatrollingMove)
        {
            if (patrolTimer <= 0f || (isGrounded && !HasGroundAhead(patrolDirection)))
            {
                isPatrollingMove = false;
                patrolTimer = patrolWaitDuration;
                patrolDirection = -patrolDirection;
                return 0f;
            }

            return patrolDirection;
        }

        if (patrolTimer <= 0f)
        {
            isPatrollingMove = true;
            patrolTimer = patrolMoveDuration;
        }

        return 0f;
    }

    private bool HasGroundAhead(int direction)
    {
        Vector2 origin = new Vector2(
            col.bounds.center.x + direction * (col.bounds.extents.x + edgeCheckOffsetX),
            col.bounds.min.y + 0.05f
        );
        return Physics2D.Raycast(origin, Vector2.down, edgeCheckDistance, groundLayer).collider != null;
    }

    private void ApplyGravity()
    {
        float nextSpeedY = rb.linearVelocity.y;

        if (isGrounded && nextSpeedY <= 0f)
        {
            nextSpeedY = 0f;
        }
        else if (nextSpeedY > 0f)
        {
            nextSpeedY -= riseGravity * Time.fixedDeltaTime;

            if (nextSpeedY <= 0f)
            {
                nextSpeedY = -fallStartSpeed;
            }
        }
        else
        {
            nextSpeedY -= fallGravity * Time.fixedDeltaTime;
        }

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, nextSpeedY);
    }

    protected override void Die()
    {
        Vector3 enemyCenter = col.bounds.center;

        isDead = true;
        StopAllCoroutines();
        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        killEffectController.Play(targetPlayer, this, enemyCenter);
    }

    public void FinishDie()
    {
        Destroy(healthBar.gameObject);
        healthBar = null;

        Color color = spriteRenderer.color;
        color.a = deadAlpha;
        spriteRenderer.color = color;
    }
}