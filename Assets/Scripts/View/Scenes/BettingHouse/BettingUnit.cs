using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;
public class BettingUnit : MonoBehaviour
{
    public Image imgBg;
    public Image imgAvatarUnit;
    public RpcResource rpcResource;

    public Material DisabledMaterial;
    public void SetDataUnit()
    {
        // print($"Id unit : {rpcResource.ResourceId}");
        // StartCoroutine(IE_SetImage(Common.RenderUnitAvatar(rpcResource.ResourceId, imgAvatarUnit), imgAvatarUnit));
        StartCoroutine(Common.RenderUnitAvatar(rpcResource.ResourceId, imgAvatarUnit));
    }

    public void SetUI(bool isActive)
    {
        print("unit av active " + isActive);
        if (isActive)
        {
            SetImageMaterial(imgBg,null);
            SetImageMaterial(imgAvatarUnit,null);
        }
        else
        {
            SetImageMaterial(imgBg,DisabledMaterial);
            SetImageMaterial(imgAvatarUnit,DisabledMaterial);
        }
    }

    private void SetImageMaterial(Image image, Material material)
    {
        image.material = material;
    }
}
