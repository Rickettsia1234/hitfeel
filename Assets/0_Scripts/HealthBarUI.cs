using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Image dotPrefab;
    [SerializeField] private Color filledColor = Color.red;
    [SerializeField] private Color emptyColor = Color.black;

    private Collider2D targetCollider;
    private RectTransform rectTransform;
    private Camera mainCamera;
    private float offsetY;
    private Image[] dots;

    public void Initialize(Collider2D targetCollider, int maxHealth, float offsetY)
    {
        this.targetCollider = targetCollider;
        this.offsetY = offsetY;
        rectTransform = GetComponent<RectTransform>();
        mainCamera = Camera.main;

        dots = new Image[maxHealth];

        for (int i = 0; i < maxHealth; i++)
        {
            dots[i] = Instantiate(dotPrefab, transform);
        }

        UpdatePosition();
    }

    public void UpdateHealth(float currentHealth)
    {
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].color = i < currentHealth ? filledColor : emptyColor;
        }
    }

    private void LateUpdate()
    {
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        Vector3 worldPosition = new Vector3(
            targetCollider.bounds.center.x,
            targetCollider.bounds.max.y + offsetY,
            targetCollider.transform.position.z
        );
        Vector3 screenPosition = mainCamera.WorldToScreenPoint(worldPosition);
        rectTransform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
    }
}