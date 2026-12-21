using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using UnityEngine.Video;

public class VideoPlayerScene : MonoBehaviour
{
    
    public RawImage rawImage; // UI RawImage to display the video
    public GameObject skipButton;
    
    // private string videoAddress = "Assets/Videos/intro-hq.mp4"; // Addressable key for the video
    private VideoPlayer videoPlayer;
	private AudioSource audioSource;
    private int skipButtonFlag = 0;
	
	//------------


    private void Awake()
    {
        rawImage.gameObject.SetActive(false);
        skipButton.gameObject.SetActive(false);
        
    }

    private void Start()
    {
        if(SoundManager.Instance is not null) SoundManager.Instance.StopBgMusic();
        
        // Create VideoPlayer and AudioSource components
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        audioSource = gameObject.AddComponent<AudioSource>();

        // Set the VideoPlayer audio output
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.SetTargetAudioSource(0, audioSource);
        
        videoPlayer.loopPointReached += OnVideoCompleted;

        // Load and play the video
        LoadAndPlayVideo();
    }

    private void LoadAndPlayVideo()
    {
        var videoAddress = Common.LoadSceneData?.initVideoData is not null ? Common.LoadSceneData.initVideoData.videoAddress : "Assets/Videos/intro-hq.mp4";
        Addressables.LoadAssetAsync<VideoClip>(videoAddress).Completed += OnVideoClipLoaded;
    }

    private void OnVideoClipLoaded(AsyncOperationHandle<VideoClip> handle)
    {
        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            VideoClip videoClip = handle.Result;

            // Set the VideoPlayer source
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;

            // Set the VideoPlayer to play on the RawImage texture
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            RenderTexture renderTexture = new RenderTexture(Screen.width, Screen.height, 0);
            videoPlayer.targetTexture = renderTexture;
            rawImage.texture = renderTexture;

            // Prepare and play the video
            videoPlayer.Prepare();
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.seekCompleted += OnVideoCompleted;
        }
        else
        {
            Debug.LogError("Failed to load video clip from Addressables.");
        }
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
	    rawImage.gameObject.SetActive(true);
        // Play the video
        videoPlayer.Play();
        audioSource.Play();
    }
    
    private void OnVideoCompleted(VideoPlayer source)
    {
        SkipAction();
    }

    public void SkipAction()
    {
        var nextScene = Common.LoadSceneData?.initVideoData is not null
            ? Common.LoadSceneData.initVideoData.nextScene
            : GameScenes.SplashScene; 
        Common.LoadScene(nextScene, showLoading:false);
    }

    private IEnumerator ShowSkipButton()
    {
        skipButtonFlag++;
        var flag = skipButtonFlag;
        
        skipButton.gameObject.SetActive(true);
        Common.setObjOpacity(skipButton, 1);
        yield return new WaitForSeconds(2);
        var anim = new AnimateHelper(1,1,0);
        
        while (anim.update())
        {
            if (flag != skipButtonFlag) yield break;

            Common.setObjOpacity(skipButton, anim.value); 
            yield return new WaitForEndOfFrame();
        }
        
        skipButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Input.anyKeyDown)
        {
            StartCoroutine(ShowSkipButton());
        }
        
        // Make the RawImage fullscreen
        if (rawImage is null) return;
        rawImage.rectTransform.anchorMin = Vector2.zero;
        rawImage.rectTransform.anchorMax = Vector2.one;
        rawImage.rectTransform.offsetMin = Vector2.zero;
        rawImage.rectTransform.offsetMax = Vector2.zero;
    }
}
