using UnityEngine;


public class CameraResolution : MonoBehaviour
{
	public Camera backgroundCam;
	
	private int _screenSizeX = 1920;
	private int _screenSizeY = 1080;

	private void RescaleCamera()
	{

		if (Screen.width == _screenSizeX && Screen.height == _screenSizeY) return;

		const float targetAspect = 16.0f / 9.0f;
		var windowAspect = (float)Screen.width / (float)Screen.height;
		var scaleHeight = windowAspect / targetAspect;
		var selectedCamera = GetComponent<Camera>();

		if (scaleHeight < 1.0f)
		{
			var rect = selectedCamera.rect;

			rect.width = 1.0f;
			rect.height = scaleHeight;
			rect.x = 0;
			rect.y = (1.0f - scaleHeight) / 2.0f;

			selectedCamera.rect = rect;
		}
		else // add pillarbox
		{
			var scaleWidth = 1.0f / scaleHeight;

			var rect = selectedCamera.rect;

			rect.width = scaleWidth;
			rect.height = 1.0f;
			rect.x = (1.0f - scaleWidth) / 2.0f;
			rect.y = 0;

			selectedCamera.rect = rect;
		}

		_screenSizeX = Screen.width;
		_screenSizeY = Screen.height;
	}


	private void OnPreCull()
	{
		if (Application.isEditor) return;
		var main = Camera.main;
		if (main != null)
		{
			var wp = main.rect;
			var nr = new Rect(0, 0, 1, 1);

			main.rect = nr;
			GL.Clear(true, true, Color.black);

			Camera.main.rect = wp;
		}

		print("OnPreCull");

	}

	// Use this for initialization
	private void Start()
	{
		RescaleCamera();
		
		if (backgroundCam == null) return;
		backgroundCam.depth = int.MinValue;
		backgroundCam.clearFlags = CameraClearFlags.SolidColor;
		backgroundCam.backgroundColor = Color.black;
		backgroundCam.cullingMask = 0;
	}

	// Update is called once per frame
	private void Update()
	{
		RescaleCamera();
	}
}
