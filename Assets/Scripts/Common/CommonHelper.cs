using UnityEngine;
using UnityEngine.UI;

public class CommonHelper
{
     public static void SetGameObjectAlpha(Image image, float alpha)
     {
          var tempColor = image.color;
          tempColor.a = alpha;
          
          image.color = tempColor;
     }
     
     public static void SetGameObjectAlpha(SpriteRenderer spriteRenderer, float alpha)
     {
          var tempColor = spriteRenderer.color;
          tempColor.a = alpha;
          
          spriteRenderer.color = tempColor;
     }
}