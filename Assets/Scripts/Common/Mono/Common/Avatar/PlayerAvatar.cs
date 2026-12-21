using UnityEngine;
using UnityEngine.UI;

public class PlayerAvatar : MonoBehaviour
{
    private bool _isDisable;

    public bool isDisable
    {
        get
        {
            return _isDisable;
        }

        set
        {
            _isDisable = value;
            OnDisableStateChange();
        }
    }
    
    public Image frame;
    public Image avatar;

    public Material DisabledMaterial;
    
    public void RenderAvatar(int avatarIndex, int frameIndex, Common.AvatarFrameSize size = Common.AvatarFrameSize.LG)
    {
        if (!gameObject.activeInHierarchy || !enabled || frame == null || avatar == null) return;

        if (avatar.gameObject.activeInHierarchy)
        {
            Common.setObjOpacity(avatar.gameObject, 0f);
            StartCoroutine(Common.RenderAvatarByIndex(avatarIndex, avatar, () =>
            {
                Common.setObjOpacity(avatar.gameObject, 1f);
            }));
        }

        if (frame.gameObject.activeInHierarchy)
        {
            Common.setObjOpacity(frame.gameObject, 0f);
            StartCoroutine(Common.RenderAvatarFrameByIndex(frameIndex, frame, size, () =>
            {
                Common.setObjOpacity(frame.gameObject, 1f);
            }));
        }
    }

    
    public void OnDisableStateChange()
    {
        if (isDisable)
        {
            frame.material = null;
            avatar.material = null;
        }
        else
        {
            frame.material = DisabledMaterial;
            avatar.material = DisabledMaterial;
        }
    }
}