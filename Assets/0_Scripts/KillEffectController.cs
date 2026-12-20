using System.Collections;
using UnityEngine;

public class KillEffectController : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private LetterboxUI letterboxUI;
    [SerializeField] private CanvasGroup healthBarCanvasGroup;
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private GameObject finishEffectPrefab;
    [SerializeField, Range(0.1f, 1f)] private float zoomRatio = 0.65f;
    [SerializeField] private float zoomInDuration = 0.2f;
    [SerializeField] private float holdDuration = 0.5f;
    [SerializeField] private float zoomOutDuration = 0.2f;
    [SerializeField] private int hitCount = 5;
    [SerializeField] private float hitInterval = 0.08f;
    [SerializeField] private float attackOffsetDistance = 0.8f;
    [SerializeField] private float hitEffectRandomOffset = 0.3f;
    [SerializeField] private float hitEffectDuration = 0.2f;
    [SerializeField] private float hitShakeIntensity = 0.08f;
    [SerializeField] private float hitShakeDuration = 0.05f;
    [SerializeField] private float returnDelay = 0.15f;
    [SerializeField] private float finishEffectDuration = 0.4f;
    [SerializeField] private float finishShakeIntensity = 0.2f;
    [SerializeField] private float finishShakeDuration = 0.25f;
    [SerializeField, Range(0.05f, 1f)] private float slowMotionScale = 0.2f;
    [SerializeField] private int sortingOrderOffset = 10;

    private Coroutine effectCoroutine;
    private Coroutine shakeCoroutine;
    private Vector3 originalPosition;
    private float originalSize;
    private float originalFixedDeltaTime;
    private bool isPlaying;

    public Transform HealthBarRoot => healthBarCanvasGroup.transform;

    public void Play(Player player, Enemy enemy, Vector3 enemyCenter)
    {
        if (isPlaying)
        {
            enemy.FinishDie();
            return;
        }

        originalPosition = targetCamera.transform.position;
        originalSize = targetCamera.orthographicSize;
        originalFixedDeltaTime = Time.fixedDeltaTime;
        isPlaying = true;

        effectCoroutine = StartCoroutine(EffectCoroutine(player, enemy, enemyCenter));
    }

    private IEnumerator EffectCoroutine(Player player, Enemy enemy, Vector3 enemyCenter)
    {
        Time.timeScale = 0f;
        player.EnterKillEffect();

        AttackObject[] attackObjects = FindObjectsByType<AttackObject>(FindObjectsSortMode.None);
        for (int i = 0; i < attackObjects.Length; i++)
        {
            Destroy(attackObjects[i].gameObject);
        }

        Vector3 originalPlayerPosition = player.transform.position;
        Vector3 originalPlayerScale = player.transform.localScale;
        int originalPlayerSortingOrder = player.SpriteRenderer.sortingOrder;
        int originalEnemySortingOrder = enemy.SpriteRenderer.sortingOrder;
        AnimatorUpdateMode originalPlayerUpdateMode = player.Animator.updateMode;
        AnimatorUpdateMode originalEnemyUpdateMode = enemy.Animator.updateMode;

        player.SpriteRenderer.sortingOrder = originalPlayerSortingOrder + sortingOrderOffset;
        enemy.SpriteRenderer.sortingOrder = originalEnemySortingOrder + sortingOrderOffset;
        player.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        enemy.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;

        healthBarCanvasGroup.alpha = 0f;
        letterboxUI.Show();

        Vector3 targetPosition = new Vector3(
            (originalPlayerPosition.x + enemyCenter.x) * 0.5f,
            (originalPlayerPosition.y + enemyCenter.y) * 0.5f,
            originalPosition.z
        );
        float targetSize = originalSize * zoomRatio;

        yield return MoveCameraCoroutine(targetPosition, targetSize, zoomInDuration);

        float startSide = originalPlayerPosition.x <= enemyCenter.x ? -1f : 1f;

        for (int i = 0; i < hitCount; i++)
        {
            float side = (i % 2 == 0) ? -startSide : startSide;
            player.transform.position = new Vector3(
                enemyCenter.x + side * attackOffsetDistance,
                enemy.transform.position.y,
                originalPlayerPosition.z
            );

            Vector3 attackScale = originalPlayerScale;
            attackScale.x = Mathf.Abs(originalPlayerScale.x) * (side > 0f ? -1f : 1f);
            player.transform.localScale = attackScale;

            Vector2 randomOffset = Random.insideUnitCircle * hitEffectRandomOffset;
            Vector3 hitEffectPosition = new Vector3(
                enemyCenter.x + randomOffset.x,
                enemyCenter.y + randomOffset.y,
                enemy.transform.position.z
            );
            Quaternion hitEffectRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            GameObject hitEffect = Instantiate(hitEffectPrefab, hitEffectPosition, hitEffectRotation);
            StartCoroutine(DestroyAfterRealtime(hitEffect, hitEffectDuration));

            StartShake(targetPosition, hitShakeIntensity, hitShakeDuration);

            yield return new WaitForSecondsRealtime(hitInterval);
        }

        player.transform.position = originalPlayerPosition;
        player.transform.localScale = originalPlayerScale;

        yield return new WaitForSecondsRealtime(returnDelay);

        Vector3 finishEffectPosition = new Vector3(enemyCenter.x, enemyCenter.y, enemy.transform.position.z);
        GameObject finishEffect = Instantiate(finishEffectPrefab, finishEffectPosition, Quaternion.identity);
        StartCoroutine(DestroyAfterRealtime(finishEffect, finishEffectDuration));

        enemy.FinishDie();

        Time.timeScale = slowMotionScale;
        Time.fixedDeltaTime = originalFixedDeltaTime * slowMotionScale;

        StartShake(targetPosition, finishShakeIntensity, finishShakeDuration);

        yield return new WaitForSecondsRealtime(holdDuration);

        StopShake();
        targetCamera.transform.position = targetPosition;

        letterboxUI.Hide();
        yield return MoveCameraCoroutine(originalPosition, originalSize, zoomOutDuration);

        player.SpriteRenderer.sortingOrder = originalPlayerSortingOrder;
        enemy.SpriteRenderer.sortingOrder = originalEnemySortingOrder;
        player.Animator.updateMode = originalPlayerUpdateMode;
        enemy.Animator.updateMode = originalEnemyUpdateMode;

        Time.timeScale = 1f;
        Time.fixedDeltaTime = originalFixedDeltaTime;

        healthBarCanvasGroup.alpha = 1f;
        player.ExitKillEffect();

        isPlaying = false;
        effectCoroutine = null;
    }

    private void StartShake(Vector3 basePosition, float intensity, float duration)
    {
        StopShake();
        shakeCoroutine = StartCoroutine(ShakeCameraCoroutine(basePosition, intensity, duration));
    }

    private void StopShake()
    {
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }
    }

    private IEnumerator ShakeCameraCoroutine(Vector3 basePosition, float intensity, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * (intensity * t);
            targetCamera.transform.position = new Vector3(basePosition.x + offset.x, basePosition.y + offset.y, basePosition.z);
            yield return null;
        }

        targetCamera.transform.position = basePosition;
        shakeCoroutine = null;
    }

    private IEnumerator MoveCameraCoroutine(Vector3 endPosition, float endSize, float duration)
    {
        Vector3 startPosition = targetCamera.transform.position;
        float startSize = targetCamera.orthographicSize;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            targetCamera.transform.position = Vector3.Lerp(startPosition, endPosition, t);
            targetCamera.orthographicSize = Mathf.Lerp(startSize, endSize, t);
            yield return null;
        }

        targetCamera.transform.position = endPosition;
        targetCamera.orthographicSize = endSize;
    }

    private IEnumerator DestroyAfterRealtime(GameObject target, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Destroy(target);
    }
}