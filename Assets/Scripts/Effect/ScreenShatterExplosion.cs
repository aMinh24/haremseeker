using System.Collections;
using UnityEngine;

public class ScreenShatterExplosion : MonoBehaviour
{
	private void Start()
	{
		StartCoroutine(cleanup());
	}

	private IEnumerator cleanup()
	{
		yield return new WaitForEndOfFrame();
		Vector3 exposionPostion = new Vector3(50f, 30f, -1f);
		var distance = 0.0f;
		var percent = 0f;


		foreach (Transform child in transform)
		{
			if (child.TryGetComponent<Rigidbody>(out Rigidbody childRigidbody))
			{
				distance = Vector3.Distance(exposionPostion, child.position);
				if (distance > 9.769199f) distance = 9.769199f;
				if (distance < 2.01115f) distance = 2.01115f;
				distance -= 2.01115f;

				percent = (distance / (9.769199f - 2.01115f));

				var expPosition = new Vector3(50f - 2.5f * (child.position.x - 50.0f), 30.0f - 2.5f * (child.position.y - 30.0f));

				StartCoroutine(pushGlass(childRigidbody, expPosition, percent, 1.0f - percent));
			}
		}

		yield return new WaitForSeconds(0.5f);
		foreach (Transform child in transform)
		{
			if (child.position.y > 34.0f) child.gameObject.SetActive(false);
		}
	}

	private IEnumerator pushGlass(Rigidbody childRigidbody, Vector3 exposionPostion, float percent, float value)
	{

		childRigidbody.mass = 0.45f + value * 0.25f;
		yield return new WaitForSeconds(percent * 0.15f);
		childRigidbody.AddExplosionForce(600 + 250 * value, exposionPostion, 100);
	}



}
