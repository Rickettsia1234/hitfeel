using System.Collections;
using UnityEngine;

public class AttackObject : MonoBehaviour
{
    [SerializeField] private Collider2D attackCollider;
    [SerializeField] private float activationDelay = 0.2f;
    [SerializeField] private float activeDuration = 0.1f;

    private void Awake()
    {
        attackCollider.enabled = false;
    }

    private void Start()
    {
        StartCoroutine(ActivateCoroutine());
    }

    public void SetDirection(int direction)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    private IEnumerator ActivateCoroutine()
    {
        yield return new WaitForSeconds(activationDelay);
        attackCollider.enabled = true;
        yield return new WaitForSeconds(activeDuration);
        Destroy(gameObject);
    }
}