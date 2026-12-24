using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;
using HaremSeeker.Contracts;

internal enum UserStatus {
	Offline, Online, Busy
}

[Serializable]
public class LoginInfoData
{
	public string accessToken;
	public string refreshToken;
}

[Serializable]
public class LoginResultData
{
	public LoginInfoData login;
}

[Serializable]
public class RegisterResultData
{
	public LoginInfoData signup;
}

[Serializable]
public class LoginData
{
	public LoginResultData data = null;
	public List<ErrorMessage> errors = null;
}

[Serializable]
public class ErrorMessage
{
	public string message;
	public string code;
}

[Serializable]
public class UserInfoData
{
	public string id = null;
	public string uid = null;
	public string email = null;
	public string name = null; //displayName
	public string userName;
	public bool isActive = false;	
	public bool isOnline = false;
	public bool isFriend = false;
	public string langTag = "en";
	public TypeLogin typeLogin=TypeLogin.None;
	[FormerlySerializedAs("isLocked")] public bool isBlocked = false;
	public bool isVerified = false;
	public UserInfoDataWallet wallet;
	//public string avatar = null;
	public int avatarGame = 0;
	public int avatarFrame = 0;
	public DateTime createdAt = new DateTime();
	public DateTime updatedAt = new DateTime();

	public static UserInfoData FromIApiUser(IApiUser user)
	{
		var metaData = JsonConvert.DeserializeObject<UserInfoMetaData>(user.Metadata);
		
		Common.print(Common.objectToJson(user));

		var avatarGame = string.IsNullOrEmpty(user.AvatarUrl) ? 0 : ( user.AvatarUrl.Contains("http") ? 0 : int.Parse(user.AvatarUrl));
		var displayName = user.DisplayName != null ? user.DisplayName : user.Username;
		
		return new UserInfoData {
			id = user.Id,
			name = displayName,
			userName = user.Username,
			avatarGame = avatarGame,
			avatarFrame = metaData?.avatarFrame ?? 0,
			isOnline = user.Online,
			langTag =user.LangTag
		};
	}
}

public class UserInfoMetaData
{
	[JsonProperty("avatar_frame_url")]
	public int avatarFrame;

	public UserInfoMetaData(int avatarFrame)
	{
		this.avatarFrame = avatarFrame;
	}
}

[Serializable]
public class UserInfoDataWallet
{
	public int xp = 0;
	public int level = 0;
}

