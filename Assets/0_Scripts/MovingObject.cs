using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class MovingObject : MonoBehaviour
{
    [SerializeField] protected float moveSpeed;
    [SerializeField] protected float maxHealth;
    [SerializeField] protected HealthBarUI healthBarPrefab;
    [SerializeField] protected float healthBarOffsetY = 0.2f;

    protected float currentHealth;
    protected int facingDirection = 1;
    protected bool isDead;

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected SpriteRenderer spriteRenderer;
    protected Animator animator;
    protected HealthBarUI healthBar;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public int FacingDirection => facingDirection;
    public bool IsDead => isDead;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        currentHealth = maxHealth;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        healthBar = Instantiate(healthBarPrefab, canvas.transform);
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

    public virtual void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= damage;
        bool shouldDie = currentHealth <= 0f;

        if (shouldDie)
        {
            currentHealth = 0f;
        }

        healthBar.UpdateHealth(currentHealth);

        if (shouldDie)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        isDead = true;
    }
}