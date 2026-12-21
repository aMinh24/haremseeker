using UnityEngine;
using System.Collections;
using Spine;
using Spine.Unity;

public class SampleSkeletonFillUse : MonoBehaviour
{

	MeshRenderer meshRenderer;
	MaterialPropertyBlock block;


	float alpha = 0.0f;
	void Start()
	{
		meshRenderer = GetComponent<MeshRenderer>();
		block = new MaterialPropertyBlock();
		meshRenderer.SetPropertyBlock(block);



		block.SetColor("_FillColor", Color.white);
		meshRenderer.SetPropertyBlock(block);
	}

	void Update()
	{
		alpha += 0.01f;
		if (alpha >= 1.0f) alpha = 0;
		block.SetFloat("_FillAlpha", alpha);
		meshRenderer.SetPropertyBlock(block);
	}

	// IEnumerator Start()
	// { // Start as a coroutine.
	// 	var state = GetComponent<SkeletonAnimation>().state;
	// 	meshRenderer = GetComponent<MeshRenderer>();

	// 	block = new MaterialPropertyBlock();
	// 	meshRenderer.SetPropertyBlock(block);

	// 	while (true)
	// 	{
	// 		yield return new WaitForSeconds(1f); // Wait 1 second.
	// 		state.SetAnimation(0, "attack1", false); // Play hit animation.
	// 		state.AddAnimation(0, "idle1", true, 0f); // Queue idle animation.
	// 		StartCoroutine(FlashRoutine()); // Flash the fill color.
	// 	}
	// }

	IEnumerator FlashRoutine()
	{
		const int Flashes = 4;

		// You can use these instead of strings.
		int fillAlpha = Shader.PropertyToID("_FillAlpha");
		int fillColor = Shader.PropertyToID("_FillColor");

		for (int i = 0; i < Flashes; i++)
		{
			block.SetFloat(fillAlpha, 1f); // Make the fill opaque.

			block.SetColor(fillColor, Color.white); // Fill with white.
			meshRenderer.SetPropertyBlock(block);
			yield return null;

			block.SetColor(fillColor, new Color(0.8f, 0, 0)); // Fill with red.
			meshRenderer.SetPropertyBlock(block);
			yield return null;

			block.SetFloat(fillAlpha, 0f); // Remove the fill.
			meshRenderer.SetPropertyBlock(block);
			yield return null;
		}
	}

}
