using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class StaticObject : MonoBehaviour
{
    protected Rigidbody2D rb;
    protected Collider2D col;

    public Rigidbody2D Rb => rb;
    public Collider2D Col => col;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.bodyType = RigidbodyType2D.Static;
    }
}