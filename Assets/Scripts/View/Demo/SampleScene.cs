using System;
using NaughtyAttributes;
using Spine.Unity;
using UnityEngine;


public class SampleScene : MonoBehaviour
{
	
	[Button]
	public void RestartScene()
	{
		Common.LoadScene(GameScenes.SampleScene);
	}
	
	[Button]
	private async void TestButton1()
	{

		print(LanguageKeys.LoginErrorLoginFail.Text());

	}


	private void Start()
	{
		Common.CleanAddressable();
		Common.ClearCache();
	}



	//--------------
	
	public GameObject skeletonUnitPrefab;
	public Transform unitHolder;
	public SkeletonDataAsset sprintSDA;
	public Material skeletonMarketMaterial;
	
	//------------
	
	public void ButtonAction()
	{	
		var unitObj = Common.duplicateObject(skeletonUnitPrefab, parent: unitHolder);

		var unitSA = new SpineAnimator(sprintSDA, unitHolder);
		unitSA.SetAnimation("idle");
		unitSA.setSkin(0);
		unitSA.Reload();
		
		var skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();
		skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;
		skeletonUnit.AnimationState.TimeScale = 1f;
		var animName = unitSA.skeletonAnimation.AnimationState.ToString();
		skeletonUnit.AnimationState.SetAnimation(0, animName, true);
		
		print("init done");
	}
	
	
	
	private async void Login()
	{
		var obj = GameObject.Find("Controller");
		obj.AddComponent<ServerController>();
		try
		{
			var session = await ServerController.Instance.Client.AuthenticateEmailAsync(
				"hoangbao24343ssa@gmail.com",
				"123456789", null, false);
			Common.gameConfig.Session = session;
			await ServerController.Instance.Socket.ConnectAsync(Common.gameConfig.Session, true);
			var account = await ServerController.Instance.Client.GetAccountAsync(Common.gameConfig.Session);
			var data = new UserInfoData
			{
				id = account.User.Id,
				name = account.User.Username,
				email = account.Email,
				avatarGame = int.Parse(account.User.AvatarUrl ?? "0"),
			};
			Common.gameConfig.Owner = data;
			
			print($"login success: {data.name} {data.id}");
		}
		catch (Exception e)
		{
			Console.WriteLine(e);
			throw;
		}
	}
}
