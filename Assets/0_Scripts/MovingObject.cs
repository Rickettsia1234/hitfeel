using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class MovingObject : MonoBehaviour
{
    [SerializeField] protected float moveSpeed;
    [SerializeField] protected float maxHealth;
    [SerializeField] protected HealthBarUI healthBarPrefab;
    [SerializeField] protected float healthBarOffsetY = 0.2f;
    [SerializeField] protected float knockbackForceX = 4f;
    [SerializeField] protected float knockbackForceY = 6f;
    [SerializeField] protected float knockbackDuration = 0.15f;
    [SerializeField] protected float controlDisableDuration = 0.5f;
    [SerializeField] protected float invincibilityDuration = 1f;
    [SerializeField, Range(0f, 1f)] protected float invincibleAlpha = 0.5f;
    [SerializeField, Range(0f, 1f)] protected float deadAlpha = 0.5f;
    [SerializeField] protected float contactDamage = 1f;
    [SerializeField] protected LayerMask trapLayer;

    protected float currentHealth;
    protected int facingDirection = 1;
    protected bool isDead;
    protected bool isInvincible;
    protected bool isKnockedBack;
    protected bool isKnockbackIgnored;
    protected bool isControlDisabled;

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected SpriteRenderer spriteRenderer;
    protected Animator animator;
    protected HealthBarUI healthBar;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public int FacingDirection => facingDirection;
    public bool IsDead => isDead;
    public Collider2D Col => col;
    public SpriteRenderer SpriteRenderer => spriteRenderer;
    public Animator Animator => animator;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        currentHealth = maxHealth;

        Transform healthBarRoot = FindFirstObjectByType<KillEffectController>().HealthBarRoot;
        healthBar = Instantiate(healthBarPrefab, healthBarRoot);
        healthBar.Initialize(col, Mathf.RoundToInt(maxHealth), healthBarOffsetY);
        healthBar.UpdateHealth(currentHealth);
    }

    protected virtual void OnEnable()
    {
        healthBar.gameObject.SetActive(true);
    }

    protected virtual void OnDisable()
    {
        if (healthBar != null)
        {
            healthBar.gameObject.SetActive(false);
        }
    }

    protected virtual void OnDestroy()
    {
        if (healthBar != null)
        {
            Destroy(healthBar.gameObject);
        }
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        HandleTrapLayerCollision(collision);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        HandleTrapLayerTrigger(other);
    }

    protected bool IsInLayerMask(int layer, LayerMask layerMask)
    {
        return (layerMask.value & (1 << layer)) != 0;
    }

    private void HandleTrapLayerCollision(Collision2D collision)
    {
        if (IsInLayerMask(collision.gameObject.layer, trapLayer))
        {
            ContactPoint2D contact = collision.GetContact(0);

            if (contact.normal.y > 0f && contact.normal.y >= Mathf.Abs(contact.normal.x))
            {
                TakeDamage(contactDamage, contact.point);
            }
        }
    }

    private void HandleTrapLayerTrigger(Collider2D other)
    {
        if (IsInLayerMask(other.gameObject.layer, trapLayer))
        {
            Vector2 hitPoint = other.ClosestPoint(col.bounds.center);
            Vector2 offset = (Vector2)col.bounds.center - hitPoint;

            if (offset.y > 0f && offset.y >= Mathf.Abs(offset.x))
            {
                TakeDamage(contactDamage, hitPoint);
            }
        }
    }

    protected virtual void Move(float horizontalInput)
    {
        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
        UpdateFacing(horizontalInput);
    }

    protected virtual void UpdateFacing(float direction)
    {
        if (direction > 0f && facingDirection != 1)
        {
            facingDirection = 1;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
        else if (direction < 0f && facingDirection != -1)
        {
            facingDirection = -1;
            Vector3 scale = transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    public virtual void TakeDamage(float damage, Vector2 damageSourcePosition)
    {
        if (isDead || isInvincible)
        {
            return;
        }

        currentHealth -= damage;

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            Die();
            return;
        }

        healthBar.UpdateHealth(currentHealth);

        if (!isKnockbackIgnored)
        {
            StartCoroutine(KnockbackCoroutine(damageSourcePosition));
        }

        StartCoroutine(ControlDisableCoroutine());
        StartCoroutine(InvincibilityCoroutine());
    }

    private IEnumerator KnockbackCoroutine(Vector2 damageSourcePosition)
    {
        isKnockedBack = true;

        float offsetX = col.bounds.center.x - damageSourcePosition.x;
        float directionX = offsetX > 0f ? 1f : (offsetX < 0f ? -1f : -facingDirection);
        rb.linearVelocity = new Vector2(directionX * knockbackForceX, knockbackForceY);

        float elapsed = 0f;

        while (elapsed < knockbackDuration)
        {
            if (!isKnockbackIgnored)
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        isKnockedBack = false;
    }

    private IEnumerator ControlDisableCoroutine()
    {
        isControlDisabled = true;

        yield return new WaitForSeconds(controlDisableDuration);

        isControlDisabled = false;
    }

    private IEnumerator InvincibilityCoroutine()
    {
        isInvincible = true;

        Color color = spriteRenderer.color;
        float originalAlpha = color.a;
        color.a = invincibleAlpha;
        spriteRenderer.color = color;

        yield return new WaitForSeconds(invincibilityDuration);

        color = spriteRenderer.color;
        color.a = originalAlpha;
        spriteRenderer.color = color;
        isInvincible = false;
    }

    protected virtual void Die()
    {
        isDead = true;
        StopAllCoroutines();

        Destroy(healthBar.gameObject);
        healthBar = null;

        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        Color color = spriteRenderer.color;
        color.a = deadAlpha;
        spriteRenderer.color = color;
    }
}