using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.InputSystem;
using Gifted;

[RequireComponent(typeof(VideoPlayer))]
public class SplashVideoController : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private string videoFileName = "intro.mp4";
    [SerializeField] private bool allowSkip = true;

    private VideoPlayer videoPlayer;
    private bool isLoading;

    private void Awake()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        videoPlayer.url = Application.streamingAssetsPath + "/" + videoFileName;

        #if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers block unmuted autoplay before user interaction
            videoPlayer.SetDirectAudioMute(0, true);
        #endif

        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.Prepare();
        videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        source.Play();
    }
    
    private void Update()
    {
        if (allowSkip && !isLoading && (Keyboard.current.anyKey.wasPressedThisFrame || Touchscreen.current.primaryTouch.press.isPressed))
        {
            LoadNextScene();
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (isLoading) return;
        isLoading = true;
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }
}
