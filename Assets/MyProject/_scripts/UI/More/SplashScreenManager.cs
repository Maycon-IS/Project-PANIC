
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using System.Collections;

[RequireComponent(typeof(VideoPlayer))]
public class SplashScreenManager : MonoBehaviour
{
    [Header("Video Settings")]
    [SerializeField]
    private string videoFile =
        "Videos/CompanyLogo.mp4";

    [SerializeField] private float prepareTimeout = 15f;
    [SerializeField] private float playbackTimeout = 30f;

    [Header("Scene Settings")]
    [SerializeField] private string nextScene = "MainMenu";

    private VideoPlayer videoPlayer;
    private bool isLoading;

    private void Awake()
    {
        isLoading = false;

        videoPlayer = GetComponent<VideoPlayer>();

        videoPlayer.Stop();
        videoPlayer.source = VideoSource.Url;
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.playbackSpeed = 1f;

        videoPlayer.url =
            Application.streamingAssetsPath.TrimEnd('/')
            + "/" + videoFile;

#if UNITY_WEBGL && !UNITY_EDITOR
        videoPlayer.audioOutputMode =
            VideoAudioOutputMode.None;
#else
        videoPlayer.audioOutputMode =
            VideoAudioOutputMode.Direct;
#endif

        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.errorReceived += OnVideoError;
    }

    private IEnumerator Start()
    {
        yield return null;

        videoPlayer.Prepare();

        float elapsed = 0f;

        while (!videoPlayer.isPrepared && !isLoading)
        {
            elapsed += Time.unscaledDeltaTime;

            if (elapsed >= prepareTimeout)
            {
                Debug.LogWarning(
                    "Tempo de preparo excedido.");

                LoadNextScene();
                yield break;
            }

            yield return null;
        }

        if (isLoading)
            yield break;

        if (videoPlayer.canSetSkipOnDrop)
        {
            videoPlayer.skipOnDrop = false;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        videoPlayer.timeReference =
            VideoTimeReference.Freerun;
#endif

        yield return null;

        if (isLoading)
            yield break;

        videoPlayer.Play();

        Debug.Log("Intro iniciada.");

        elapsed = 0f;

        while (!isLoading)
        {
            elapsed += Time.unscaledDeltaTime;

            if (elapsed >= playbackTimeout)
            {
                Debug.LogWarning(
                    "Tempo de reprodução excedido.");

                LoadNextScene();
                yield break;
            }

            yield return null;
        }
    }

    private void OnVideoFinished(VideoPlayer player)
    {
        Debug.Log("Intro finalizada.");
        LoadNextScene();
    }

    private void OnVideoError(
        VideoPlayer player, string message)
    {
        Debug.LogWarning("Erro no vídeo: " + message);
        LoadNextScene();
    }

    public void SkipIntro()
    {
        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (isLoading)
            return;

        isLoading = true;

        videoPlayer.Stop();

        SceneManager.LoadSceneAsync(nextScene);
    }

    private void OnDestroy()
    {
        if (videoPlayer == null)
            return;

        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.errorReceived -= OnVideoError;

        videoPlayer.Stop();
    }
}
