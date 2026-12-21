using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

public class AccountAvatar : MonoBehaviour
{
    public Image img;

    [Header("Frames")]
    public Image frame;
    public Sprite defaultFrame;
    public Sprite activeFrame;
    [Header("Events")]
    public Action<AvatarInfoData, Action> onSelect = null;
    [Header("Read only")]
    public Material grayScale = null;
    private AvatarInfoData _avaConfig = null;
    public bool isSelected = false;
    [System.Obsolete]
    private IEnumerator Start()
    {
        yield return new WaitUntil(() => Common.gameConfig.Owner != null);
        UpdateSelectStatus();
        //Selected();
    }
    public void UpdateSelectStatus()
    {
        if (_avaConfig == null) return;
        isSelected = Common.gameConfig.Owner.avatarGame == _avaConfig.id;
        img.color = isSelected ? new Color(1f, 1f,1f) : new Color(0.5960785f, 0.5960785f, 0.5960785f);
        frame.sprite = isSelected ? activeFrame : defaultFrame;
    }
    
    public void Render(AvatarInfoData config) {
        _avaConfig = config;
        StartCoroutine(Common.RenderAvatarByIndex(_avaConfig.id, img, () =>
        {
            try
            {
                //khoa: Cause bug not find path image of avatar
              /*  var resizer = img.GetComponent<ResizeHelper>();
                if (resizer != null)
                {
                    resizer.Refresh();
                }*/
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }));
        UpdateSelectStatus();
    }
    public void SelectAvatar()
    {
        // acSetting.OnAvatarSelected(this);
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        onSelect?.Invoke(_avaConfig, null);
    }
}
