using UnityEditor;
using UnityEngine;

public class SetBuildAppBundle
{
    [MenuItem("Build/Enable App Bundle")]
    public static void EnableAppBundle()
    {
        EditorUserBuildSettings.buildAppBundle = true;
        Debug.Log("Build App Bundle (Google Play) enabled.");
    }

    [MenuItem("Build/Disable App Bundle")]
    public static void DisableAppBundle()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Debug.Log("Build App Bundle (Google Play) disabled.");
    }
}