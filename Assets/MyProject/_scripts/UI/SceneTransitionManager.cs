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
    [SerializeField] private GameObject background;
    [SerializeField] private RawImage screenImage;
    [SerializeField] private RawImage nextScreenImage;

    [Header("Transicao Vertical")]
    [SerializeField] private float verticalDuration = 0.65f;

    private Texture2D nextCapturedScreen;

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
        nextScreenImage.enabled = false;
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

        if (type == TransitionType.Vertical)
        {
            StartCoroutine(VerticalSceneRoutine(sceneName));
        }
        else
        {
            StartCoroutine(TransitionRoutine(sceneName, type));
        }
    }

    public void ShowPanelVertical(GameObject panel)
    {
        if (IsTransitioning || panel == null)
            return;

        StartCoroutine(VerticalPanelRoutine(panel));
    }

    private IEnumerator VerticalPanelRoutine(GameObject panel)
    {
        IsTransitioning = true;

        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        // Captura o gameplay antes do resultado.
        capturedScreen =
            CaptureScreen();

        screenImage.texture = capturedScreen;

        // Exibe o painel de resultado.
        panel.SetActive(true);

        yield return null;
        yield return new WaitForEndOfFrame();

        // Captura a tela com o resultado.
        nextCapturedScreen =
            CaptureScreen();

        nextScreenImage.texture = nextCapturedScreen;

        yield return AnimateVertical();

        FinishVerticalTransition();
    }

    private Texture2D CaptureScreen()
    {
        Texture2D texture = new Texture2D(
            Screen.width,
            Screen.height,
            TextureFormat.RGB24,
            false,
            false
        );

        texture.ReadPixels(
            new Rect(
                0,
                0,
                Screen.width,
                Screen.height
            ),
            0,
            0
        );

        texture.Apply(false, false);

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        return texture;
    }

    private IEnumerator TransitionRoutine(
        string sceneName,
        TransitionType type)
    {
        IsTransitioning = true;

        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        capturedScreen =
            CaptureScreen();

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
            CaptureScreen();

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

    private IEnumerator VerticalSceneRoutine(string sceneName)
    {
        IsTransitioning = true;

        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        // Captura a tela antiga.
        capturedScreen =
            CaptureScreen();

        screenImage.texture = capturedScreen;
        screenImage.enabled = true;

        screenImage.rectTransform.localScale = Vector3.one;
        screenImage.rectTransform.anchoredPosition = Vector2.zero;

        nextScreenImage.enabled = false;

        background.SetActive(true);
        transitionCanvas.enabled = true;

        Time.timeScale = 1f;

        // Carrega a proxima cena.
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        yield return operation;
        yield return null;

        // Captura a nova tela.
        transitionCanvas.enabled = false;

        yield return new WaitForEndOfFrame();

        nextCapturedScreen =
            CaptureScreen();

        nextScreenImage.texture = nextCapturedScreen;

        yield return AnimateVertical();

        FinishVerticalTransition();
    }

    private IEnumerator AnimateVertical()
    {
        RectTransform oldRect = screenImage.rectTransform;
        RectTransform newRect = nextScreenImage.rectTransform;

        float height = transitionCanvas
            .GetComponent<RectTransform>().rect.height;

        oldRect.localScale = Vector3.one;
        oldRect.anchoredPosition = Vector2.zero;

        newRect.localScale = Vector3.one * 0.75f;
        newRect.anchoredPosition = Vector2.down * height;

        screenImage.enabled = true;
        nextScreenImage.enabled = true;

        background.SetActive(true);
        transitionCanvas.enabled = true;

        float elapsed = 0f;
        float totalDuration = Mathf.Max(0.01f, verticalDuration);

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / totalDuration);

            t = Mathf.SmoothStep(0f, 1f, t);

            // Tela antiga sobe e diminui.
            oldRect.anchoredPosition = Vector2.Lerp(
                Vector2.zero,
                Vector2.up * height * 1.1f,
                t
            );

            oldRect.localScale = Vector3.Lerp(
                Vector3.one,
                Vector3.one * 0.65f,
                t
            );

            // Nova tela sobe e aumenta.
            newRect.anchoredPosition = Vector2.Lerp(
                Vector2.down * height,
                Vector2.zero,
                t
            );

            newRect.localScale = Vector3.Lerp(
                Vector3.one * 0.75f,
                Vector3.one,
                t
            );

            yield return null;
        }

        newRect.localScale = Vector3.one;
        newRect.anchoredPosition = Vector2.zero;
    }

    private void FinishVerticalTransition()
    {
        transitionCanvas.enabled = false;

        screenImage.texture = null;
        nextScreenImage.texture = null;

        Destroy(capturedScreen);
        Destroy(nextCapturedScreen);

        capturedScreen = null;
        nextCapturedScreen = null;

        screenImage.rectTransform.localScale = Vector3.one;
        screenImage.rectTransform.anchoredPosition = Vector2.zero;

        screenImage.enabled = true;
        nextScreenImage.enabled = false;

        IsTransitioning = false;
    }
}