using System;
using System.Threading.Tasks;
using UnityEngine;

public class AutoUpdate
{
    public static async Task<RSCheckVersionResult> CheckForUpdate()
    {
#if UNITY_EDITOR
        return new RSCheckVersionResult {
            newVersionAvailable = false
        };
#endif

        var version = await ServerController.Instance.Rpc.GetParameter( "version_mobile");
        if (Application.platform==RuntimePlatform.WindowsPlayer || Application.platform==RuntimePlatform.OSXPlayer)
        {
            version=await ServerController.Instance.Rpc.GetParameter( "version_steam");
        }
        Debug.Log("Version Game:"+version);
        var serverConfig = Common.jsonToObject<RSVersionConfig>(version);
        var currentVersion = Application.version;
        var result = new RSCheckVersionResult
        {
            newVersionAvailable = true,
            versionConfig = serverConfig
        };

        if (CompareVersions(serverConfig.version, currentVersion) > 0)
        {
            if (CompareVersions(currentVersion, serverConfig.force) <= 0)
            {
                result.message =
                    $"A new version ({serverConfig.version}) is available and must be updated.";
                result.forceUpdate = true;
            }
            else if (CompareVersions(currentVersion, serverConfig.recommend) <= 0)
            {
                result.message =
                    $"A new version ({serverConfig.version}) is available and it is recommended to update. Would you like to update?";
            }
            else
            {
                result.message =
                    $"A new version ({serverConfig.version}) is available. Would you like to update?";
            }

            if (!string.IsNullOrEmpty(serverConfig.updateLog))
            {
                result.message = $"<line-height=120%>{result.message}\n<line-height=105%>\n<color=#CCCCCC>Update Notes:\n<line-height=100%>{serverConfig.updateLog.Replace("\\n", "\n")}</color>";
            }
        }
        else
        {
            result.newVersionAvailable = false;
            result.message = $"You have the latest version ({currentVersion}) installed.";
        }

        return result;
    }
    
    private static int CompareVersions(string version1, string version2)
    {
        var v1 = new Version(version1);
        var v2 = new Version(version2);
        return v1.CompareTo(v2);
    }

    public static void DownloadNewVersion(RSVersionConfig versionConfig)
    {
        switch (Application.platform)
        {
            case RuntimePlatform.IPhonePlayer:
                HaremSeeker.Offline.OfflineNetworkGuard.Default.RecordBlocked(
                    versionConfig?.download?.ios ?? "AutoUpdate.DownloadNewVersion.ios",
                    "External store URL disabled in offline mode");
                Debug.Log("[AutoUpdate] Offline mode: skipped opening iOS update URL.");
                break;
            case RuntimePlatform.Android:
                HaremSeeker.Offline.OfflineNetworkGuard.Default.RecordBlocked(
                    versionConfig?.download?.android ?? "AutoUpdate.DownloadNewVersion.android",
                    "External store URL disabled in offline mode");
                Debug.Log("[AutoUpdate] Offline mode: skipped opening Android update URL.");
                break;
            case RuntimePlatform.WindowsPlayer:
            case RuntimePlatform.OSXPlayer:
                HaremSeeker.Offline.OfflineNetworkGuard.Default.RecordBlocked(
                    versionConfig?.download?.steam ?? "AutoUpdate.DownloadNewVersion.steam",
                    "External store URL disabled in offline mode");
                Debug.Log("[AutoUpdate] Offline mode: skipped opening Steam update URL.");
                break;
            case RuntimePlatform.OSXEditor:
            case RuntimePlatform.WindowsEditor:
            default:
                HaremSeeker.Offline.OfflineNetworkGuard.Default.RecordBlocked(
                    versionConfig?.download?.web ?? "AutoUpdate.DownloadNewVersion.web",
                    "External update URL disabled in offline mode");
                Debug.Log("[AutoUpdate] Offline mode: skipped opening web update URL.");
                break;
        }
    }
}