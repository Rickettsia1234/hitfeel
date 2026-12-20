using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MovingObject
{
    [SerializeField] private float jumpForce = 8f;
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float coyoteTime = 0.15f;
    [SerializeField] private float riseGravity = 20f;
    [SerializeField] private float fallGravity = 80f;
    [SerializeField] private float fallStartSpeed = 5f;
    [SerializeField] private float groundCheckHeight = 0.1f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField, Range(0.01f, 0.2f)] private float decelerationTime = 0.1f;
    [SerializeField] private float pressFriction = 0f;
    [SerializeField] private float releaseFriction = 10f;
    [SerializeField] private GameObject attackPrefab;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private float attackDuration = 0.3f;
    [SerializeField] private Vector2 attackSpawnOffset;

    private float horizontalInput;
    private float coyoteTimer;
    private float attackCooldownTimer;
    private bool isGrounded;
    private bool jumpRequested;
    private bool jumpCutRequested;
    private bool isAttacking;
    private bool isInKillEffect;

    private Coroutine attackFreezeCoroutine;
    private Vector3 savedPosition;
    private Vector2 savedVelocity;
    private float savedGravityScale;
    private RigidbodyConstraints2D savedConstraints;

    private Vector3 killEffectSavedPosition;
    private Vector3 killEffectSavedScale;
    private Vector2 killEffectSavedVelocity;
    private bool killEffectSavedSimulated;

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        base.OnCollisionEnter2D(collision);
        HandleEnemyLayerCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleEnemyLayerCollision(collision);
    }

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        base.OnTriggerEnter2D(other);
        HandleEnemyLayerTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleEnemyLayerTrigger(other);
    }

    private void HandleEnemyLayerCollision(Collision2D collision)
    {
        if (IsInLayerMask(collision.gameObject.layer, enemyLayer))
        {
            Vector2 hitPoint = collision.GetContact(0).point;
            TakeDamage(contactDamage, hitPoint);
        }
    }

    private void HandleEnemyLayerTrigger(Collider2D other)
    {
        if (IsInLayerMask(other.gameObject.layer, enemyLayer))
        {
            Vector2 hitPoint = other.ClosestPoint(col.bounds.center);
            TakeDamage(contactDamage, hitPoint);
        }
    }

    public void EnterKillEffect()
    {
        isInKillEffect = true;

        if (isAttacking)
        {
            StopCoroutine(attackFreezeCoroutine);
            attackFreezeCoroutine = null;
            rb.constraints = savedConstraints;
            rb.gravityScale = savedGravityScale;
            transform.position = savedPosition;
            rb.position = savedPosition;
            rb.linearVelocity = savedVelocity;
            isKnockbackIgnored = false;
            isAttacking = false;
            killEffectSavedVelocity = savedVelocity;
        }
        else
        {
            killEffectSavedVelocity = rb.linearVelocity;
        }

        killEffectSavedPosition = transform.position;
        killEffectSavedScale = transform.localScale;
        killEffectSavedSimulated = rb.simulated;

        horizontalInput = 0f;
        jumpRequested = false;
        jumpCutRequested = false;
        rb.simulated = false;
    }

    public void ExitKillEffect()
    {
        transform.position = killEffectSavedPosition;
        transform.localScale = killEffectSavedScale;
        rb.position = killEffectSavedPosition;
        rb.linearVelocity = killEffectSavedVelocity;
        rb.simulated = killEffectSavedSimulated;
        isInKillEffect = false;
    }

    private void Update()
    {
        if (isDead || isInKillEffect)
        {
            return;
        }

        if (attackCooldownTimer > 0f)
        {
            attackCooldownTimer -= Time.deltaTime;
        }

        if (isAttacking)
        {
            return;
        }

        if (isControlDisabled)
        {
            horizontalInput = 0f;
            jumpRequested = false;
            jumpCutRequested = false;
            return;
        }

        horizontalInput = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            horizontalInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            horizontalInput += 1f;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
        }

        if (Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            jumpCutRequested = true;
        }

        if (Keyboard.current.jKey.wasPressedThisFrame && attackCooldownTimer <= 0f)
        {
            SpawnAttack();
            attackCooldownTimer = attackCooldown;
            attackFreezeCoroutine = StartCoroutine(AttackFreezeCoroutine());
        }
    }

    private void SpawnAttack()
    {
        Vector3 spawnPosition = new Vector3(
            transform.position.x + attackSpawnOffset.x * facingDirection,
            transform.position.y + attackSpawnOffset.y,
            transform.position.z
        );
        GameObject attackObject = Instantiate(attackPrefab, spawnPosition, Quaternion.identity);
        attackObject.GetComponent<AttackObject>().SetDirection(facingDirection);
    }

    private IEnumerator AttackFreezeCoroutine()
    {
        isAttacking = true;
        isKnockbackIgnored = true;

        savedPosition = transform.position;
        savedVelocity = rb.linearVelocity;
        savedGravityScale = rb.gravityScale;
        savedConstraints = rb.constraints;

        horizontalInput = 0f;
        jumpRequested = false;
        jumpCutRequested = false;

        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;

        yield return new WaitForSeconds(attackDuration);

        rb.constraints = savedConstraints;
        rb.gravityScale = savedGravityScale;
        transform.position = savedPosition;
        rb.position = savedPosition;
        rb.linearVelocity = savedVelocity;

        isKnockbackIgnored = false;
        isAttacking = false;
        attackFreezeCoroutine = null;
    }

    private void FixedUpdate()
    {
        if (isDead || isAttacking || isInKillEffect)
        {
            return;
        }

        CheckGround();

        if (isControlDisabled)
        {
            horizontalInput = 0f;
            jumpRequested = false;
            jumpCutRequested = false;
        }

        if (!isKnockedBack)
        {
            Move(horizontalInput);
        }

        ApplyGravity();
        HandleJump();
    }

    private void CheckGround()
    {
        Vector2 boxCenter = new Vector2(col.bounds.center.x, col.bounds.min.y);
        Vector2 boxSize = new Vector2(col.bounds.size.x * 0.9f, groundCheckHeight);
        isGrounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;

        if (isGrounded && rb.linearVelocity.y <= 0.01f)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }
    }

    protected override void Move(float horizontalInput)
    {
        float targetSpeed = horizontalInput * moveSpeed;
        float nextSpeedX = rb.linearVelocity.x;

        if (horizontalInput != 0f)
        {
            nextSpeedX = Mathf.MoveTowards(targetSpeed, 0f, pressFriction * Time.fixedDeltaTime);
        }
        else
        {
            float rate = (moveSpeed / decelerationTime) + releaseFriction;
            nextSpeedX = Mathf.MoveTowards(nextSpeedX, 0f, rate * Time.fixedDeltaTime);
        }

        rb.linearVelocity = new Vector2(nextSpeedX, rb.linearVelocity.y);
        UpdateFacing(horizontalInput);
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

    private void HandleJump()
    {
        if (jumpRequested)
        {
            if (coyoteTimer > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                coyoteTimer = 0f;
            }

            jumpRequested = false;
        }

        if (jumpCutRequested)
        {
            if (rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            }

            jumpCutRequested = false;
        }
    }
}