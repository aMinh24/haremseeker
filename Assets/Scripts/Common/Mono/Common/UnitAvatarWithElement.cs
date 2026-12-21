using UnityEngine;
using UnityEngine.UI;

public class UnitAvatarWithElement : UnitAvatar
{

    [SerializeField] private Image _iconElement;
    public ElementalSpriteRenderer ElementalRenderer;

    public UnitInfo UnitInfo
    {
        set
        {
            RenderAvatar(value.id);

            if (ElementalRenderer == null)
            {

                Logger.Error("ElementalRenderer is not set");
                return;
            }
            ElementalRenderer.RenderElemental(_iconElement, value.element);
        }
    }
    
    
}