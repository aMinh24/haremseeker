using UnityEngine;
using UnityEngine.UI;

public class AvaEnemy : MonoBehaviour
{
    [SerializeField] private Image avaImg;
    [SerializeField] private Image elImg;
    [SerializeField] private ElementalSpriteRenderer _elementalSpriteRenderer;


    private UnitConfig _enemy;
    public UnitConfig enemy
    {
        get { return _enemy; }
        set
        {
            _enemy = value;
            
            StartCoroutine(Common.RenderUnitAvatar(enemy.unitInfo.id, avaImg));
            
            _elementalSpriteRenderer.RenderElemental(elImg, value.unitInfo.element, () =>
            {
                elImg.color = Color.white;
                elImg.SetNativeSize();
            });

            // switch (value.unitInfo.element) {
            //     case ElementType.Earth:
            //         StartCoroutine(Common.loadSprite("hero info/icon-earth.png", loadedElement));
            //         break;
            //     case ElementType.Water:
            //         StartCoroutine(Common.loadSprite("hero info/icon-water.png", loadedElement));
            //         break;
            //     case ElementType.Fire:
            //         StartCoroutine(Common.loadSprite("hero info/icon-fire.png", loadedElement));
            //         break;
            //     case ElementType.Wind:
            //         StartCoroutine(Common.loadSprite("hero info/icon-wind.png", loadedElement));
            //         break;
            // }
        }
    }
}
