using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HaremSeeker.Core.UI
{
    public enum UIBackdropMode
    {
        Blur = 0,
        DarkOverlay = 1,
        None = 2,
        Transparent = 3
    }

    /// <summary>
    /// Decoupled request descriptor supporting direct prefabs or lazy Addressables keys.
    /// </summary>
    public sealed class UIRequest
    {
        public GameObject Prefab;
        public string AddressKey;
        public AssetReference AssetReference;
        public UILayer Layer = UILayer.Popup;
        public UIBackdropMode BackdropMode = UIBackdropMode.Blur;
        public bool ShouldAnimate = true;
        public bool ShouldCloseOnOpenAnother = false;
        public bool ShouldDismissOnOutsideClick = false;
        public bool ShouldPreventDuplicate = false;
        public bool IsActionPopup = false;
        public Action<GameObject> OnBeforeSpawn;
        public Action<GameObject> OnAfterSpawn;
        public Action OnClosed;

        public string ResolveAddressKey()
        {
            if (!string.IsNullOrEmpty(AddressKey))
            {
                return AddressKey;
            }

            return UIManager.ResolveKey(AssetReference);
        }
    }
}
