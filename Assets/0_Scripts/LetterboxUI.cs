using System.Collections;
using UnityEngine;

public class LetterboxUI : MonoBehaviour
{
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [SerializeField] private float targetHeight = 140f;
    [SerializeField] private float transitionDuration = 0.2f;

    private Coroutine transitionCoroutine;

    private void Awake()
    {
        SetHeight(0f);
    }

    public void Show()
    {
        StartTransition(targetHeight);
    }

    public void Hide()
    {
        StartTransition(0f);
    }

    private void StartTransition(float endHeight)
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }

        transitionCoroutine = StartCoroutine(TransitionCoroutine(endHeight));
    }

    private IEnumerator TransitionCoroutine(float endHeight)
    {
        float startHeight = topBar.rect.height;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            SetHeight(Mathf.Lerp(startHeight, endHeight, t));
            yield return null;
        }

        SetHeight(endHeight);
        transitionCoroutine = null;
    }

    private void SetHeight(float height)
    {
        topBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        bottomBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }
}