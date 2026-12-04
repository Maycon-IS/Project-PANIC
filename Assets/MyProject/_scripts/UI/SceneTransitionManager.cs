using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance
    {
        get;
        private set;
    }

    public enum TransitionType
    {
        Scale,
        Vertical
    }

    [Header("Referencias")]
    [SerializeField] private Canvas transitionCanvas;
    [SerializeField] private RawImage screenImage;
    [SerializeField] private GameObject background;

    [Header("Configuracoes")]
    [SerializeField] private float duration = 0.4f;

    public bool IsTransitioning { get; private set; }

    private Texture2D capturedScreen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        transitionCanvas.enabled = false;
    }

    public void LoadScene(
        string sceneName,
        TransitionType type = TransitionType.Scale)
    {
        if (IsTransitioning)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "Cena nao encontrada: " + sceneName
            );

            return;
        }

        StartCoroutine(
            TransitionRoutine(sceneName, type)
        );
    }

    private IEnumerator TransitionRoutine(
        string sceneName,
        TransitionType type)
    {
        IsTransitioning = true;

        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        capturedScreen =
            ScreenCapture.CaptureScreenshotAsTexture();

        screenImage.texture = capturedScreen;

        RectTransform rect = screenImage.rectTransform;

        rect.localScale = Vector3.one;
        rect.anchoredPosition = Vector2.zero;

        background.SetActive(true);
        transitionCanvas.enabled = true;

        float height =
            transitionCanvas.GetComponent<RectTransform>()
            .rect.height;

        Vector3 exitScale =
            type == TransitionType.Scale
            ? Vector3.zero
            : Vector3.one * 0.65f;

        Vector2 exitPosition =
            type == TransitionType.Scale
            ? Vector2.zero
            : Vector2.up * height;

        yield return AnimateScreen(
            Vector3.one,
            exitScale,
            Vector2.zero,
            exitPosition
        );

        screenImage.enabled = false;

        Time.timeScale = 1f;

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        yield return operation;
        yield return null;

        // Captura a nova cena.
        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        screenImage.texture = null;
        Destroy(capturedScreen);

        capturedScreen =
            ScreenCapture.CaptureScreenshotAsTexture();

        screenImage.texture = capturedScreen;

        Vector3 enterScale =
            type == TransitionType.Scale
            ? Vector3.zero
            : Vector3.one * 0.75f;

        Vector2 enterPosition =
            type == TransitionType.Scale
            ? Vector2.zero
            : Vector2.down * height;

        rect.localScale = enterScale;
        rect.anchoredPosition = enterPosition;

        screenImage.enabled = true;
        transitionCanvas.enabled = true;

        yield return AnimateScreen(
            enterScale,
            Vector3.one,
            enterPosition,
            Vector2.zero
        );

        transitionCanvas.enabled = false;

        screenImage.texture = null;

        Destroy(capturedScreen);
        capturedScreen = null;

        IsTransitioning = false;
    }

    private IEnumerator AnimateScreen(
        Vector3 startScale,
        Vector3 endScale,
        Vector2 startPosition,
        Vector2 endPosition)
    {
        float elapsed = 0f;
        float animationDuration =
            Mathf.Max(0.01f, duration);

        RectTransform rect = screenImage.rectTransform;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / animationDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            rect.localScale = Vector3.Lerp(
                startScale,
                endScale,
                t
            );

            rect.anchoredPosition = Vector2.Lerp(
                startPosition,
                endPosition,
                t
            );

            yield return null;
        }

        rect.localScale = endScale;
        rect.anchoredPosition = endPosition;
    }
}