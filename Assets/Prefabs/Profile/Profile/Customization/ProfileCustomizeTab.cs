using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ProfileCustomizeTab : MonoBehaviour
{
    public Image image;
    
    [Header("Inputs")]
    public ProfileCustomizeSelect.ProfileCustomizeType profileCustomizeType;

    public void Start()
    {
        Common.setObjOpacity(image.gameObject,0f);
        
        switch (profileCustomizeType)
        {
            case ProfileCustomizeSelect.ProfileCustomizeType.Avatar:
                StartCoroutine(Common.RenderAvatarByIndex(Common.gameConfig.Owner.avatarGame, image, () =>
                {
                    Common.setObjOpacity(image.gameObject,1f);
                }));
                break;
            case ProfileCustomizeSelect.ProfileCustomizeType.Frame:
                StartCoroutine(Common.RenderAvatarFrameByIndex(Common.gameConfig.Owner.avatarFrame, image, Common.AvatarFrameSize.LG,
                    () =>
                    {
                        Common.setObjOpacity(image.gameObject,1f);
                    }));
                break;
        }
        
        image.preserveAspect = true;
    }
}
