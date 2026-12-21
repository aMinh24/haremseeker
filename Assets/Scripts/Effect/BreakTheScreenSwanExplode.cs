using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class BreakTheScreenSwanExplode : MonoBehaviour
{

	[SerializeField] private Material shatterMaterial;
	[SerializeField] private VideoClip clip_1;
	[SerializeField] private VideoClip clip_2;
	[SerializeField] private VideoClip clip_3;
	[SerializeField] private VideoClip clip_4;
	[SerializeField] private VideoClip clip_5;
	[SerializeField] private VideoClip clip_6;
	[SerializeField] private GameObject shatterVfx;
	[SerializeField] private GameObject videoPlayer;
	[SerializeField] private GameObject shatterCam;

	private Transform shatterVfxTrans;
	private Transform explodeTrans;
	private GameObject shatterObj;
	private GameObject videoPlayerObj;
	private BoxCollider boxCollider;
	private bool isActive = false;
	private int battleNum = 1;
	private bool isVideoLoaded = false;

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.T))
		{
			isActive = true;
			startAction();
			StartCoroutine(CoroutineScreenShot(battleNum));
		}

		if (!isActive)
		{
			Destroy(shatterObj);
			Destroy(videoPlayerObj);
		}
	}


	private void startAction()
	{
		// Instantiate at position (0, 0, 0) and zero rotation.
		shatterObj = Instantiate(shatterVfx, new Vector3(30.40503f, -2.615412f, 7.542355f), Quaternion.identity);
		videoPlayerObj = Instantiate(videoPlayer, new Vector3(30.40503f, -2.615412f, 7.542355f), Quaternion.identity);
		videoPlayerObj.SetActive(false);
		shatterVfxTrans = shatterObj.transform;
		explodeTrans = shatterVfxTrans.Find("Sliced");
		explodeTrans.gameObject.SetActive(false);

		Transform boxColliderTrans = shatterVfxTrans.Find("BoxCollider");
		boxCollider = boxColliderTrans.GetComponent<BoxCollider>();
	}

	private IEnumerator CoroutineScreenShot(int battleIndex)
	{
		yield return new WaitForEndOfFrame();

		VideoPlayer video = videoPlayerObj.GetComponent<VideoPlayer>();
		video.targetCamera = shatterCam.GetComponent<Camera>();



		videoPlayerObj.SetActive(true);

		switch (battleIndex)
		{
			case 0:
			default:
				video.clip = clip_1;
				break;
			case 1:
				video.clip = clip_2;
				break;
			case 2:
				video.clip = clip_3;
				break;
			case 3:
				video.clip = clip_4;
				break;
			case 4:
				video.clip = clip_5;
				break;
			case 5:
				video.clip = clip_6;
				break;
		}
		isVideoLoaded = false;
		video.playOnAwake = false;
		video.isLooping = false;
		video.loopPointReached += EndReached;
		video.prepareCompleted += VideoLoaded;
		video.Play();

		while (!isVideoLoaded) yield return new WaitForEndOfFrame();


		yield return new WaitForSeconds(0.125f);
		video.targetCameraAlpha = 0;
		yield return new WaitForEndOfFrame();
		explodeTrans.gameObject.SetActive(true);
		yield return new WaitForEndOfFrame();
		video.targetCameraAlpha = 1.0f;


	}

	private void VideoLoaded(VideoPlayer source)
	{
		print("Video loaded");
		int width = Screen.width;
		int height = Screen.height;

		Texture2D screenshotTexture2D = new Texture2D(width, height, TextureFormat.ARGB32, false);

		Rect rect = new Rect(0, 0, width, height);
		screenshotTexture2D.ReadPixels(rect, 0, 0);
		screenshotTexture2D.Apply();

		shatterMaterial.SetTexture("_BaseMap", screenshotTexture2D);

		isVideoLoaded = true;
	}

	private void EndReached(VideoPlayer vp)
	{
		isActive = false;
		vp.playbackSpeed = vp.playbackSpeed / 10.0F;
		explodeTrans.gameObject.SetActive(isActive);
		videoPlayerObj.SetActive(isActive);
		boxCollider.enabled = isActive;
		battleNum++;
		if (battleNum >= 7)
		{
			battleNum = 1;
		}
	}


}
