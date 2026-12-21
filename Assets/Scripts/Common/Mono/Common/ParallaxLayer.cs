using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
	public float multiplier = 0.0f;
	public bool horizontalOnly = true;
	public float positionOffsetX = 0.0f;
	public float positionOffsetY = 0.0f;

	private Transform cameraTransform;
	public Vector3 startCameraPos { get; private set; }
	public Vector3 startPos { get; private set; }

	private void Start()
	{
		cameraTransform = Camera.main.transform;
		startCameraPos = cameraTransform.position;
		startPos = transform.position;
	}


	private void LateUpdate()
	{
		var position = startPos + new Vector3(positionOffsetX, positionOffsetY);
		if (horizontalOnly)
			position.x += multiplier * (cameraTransform.position.x - startCameraPos.x);
		else
			position += multiplier * (cameraTransform.position - startCameraPos);

		transform.position = position;
	}
}
