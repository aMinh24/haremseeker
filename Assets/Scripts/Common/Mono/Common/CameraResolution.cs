using UnityEngine;


public class CameraResolution : MonoBehaviour
{
	public Camera backgroundCam;
	
	private Camera _selectedCamera;
	private int _lastScreenWidth = -1;
	private int _lastScreenHeight = -1;

	private void RescaleCamera()
	{
		if (Screen.width <= 0 || Screen.height <= 0) return;
		if (Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight) return;

		if (_selectedCamera == null)
		{
			_selectedCamera = GetComponent<Camera>();
			if (_selectedCamera == null) return;
		}

		const float targetAspect = 16.0f / 9.0f;
		var windowAspect = (float)Screen.width / (float)Screen.height;
		var scaleHeight = windowAspect / targetAspect;

		if (scaleHeight < 1.0f)
		{
			var rect = _selectedCamera.rect;

			rect.width = 1.0f;
			rect.height = scaleHeight;
			rect.x = 0;
			rect.y = (1.0f - scaleHeight) / 2.0f;

			_selectedCamera.rect = rect;
		}
		else // add pillarbox
		{
			var scaleWidth = 1.0f / scaleHeight;

			var rect = _selectedCamera.rect;

			rect.width = scaleWidth;
			rect.height = 1.0f;
			rect.x = (1.0f - scaleWidth) / 2.0f;
			rect.y = 0;

			_selectedCamera.rect = rect;
		}

		_lastScreenWidth = Screen.width;
		_lastScreenHeight = Screen.height;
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

			main.rect = wp;
		}
	}

	// Use this for initialization
	private void Start()
	{
		_selectedCamera = GetComponent<Camera>();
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
		if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
		{
			RescaleCamera();
		}
	}
}
