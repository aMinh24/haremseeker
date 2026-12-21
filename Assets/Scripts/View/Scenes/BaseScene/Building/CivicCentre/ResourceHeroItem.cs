using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
public class ResourceHeroItem : MonoBehaviour
{
   public Image resourceImg;
   public TextMeshProUGUI quantityText;
   public string id;
   public bool checkActiveIcon = false;
   public GameObject checkIcon;
   public GameObject opacity;
   
   public void SetData(string id, int quantity)
   {
      if (id != this.id)
      {
         this.id = id;
         StartCoroutine(RenderRewardIcon(id, resourceImg));
      }
      
      quantityText.text = quantity.ToString();
   }

   public void CheckIconActive(bool isActive)
   {
      opacity.SetActive(isActive);
      checkIcon.SetActive(isActive);
   }
   private IEnumerator RenderRewardIcon(string rewardId, Image image)
   {
     
      image.color = new Color(image.color.r, image.color.g, image.color.b, 0f);
      yield return StartCoroutine(Common.RenderResourceIcon(rewardId, image));

      image.color = new Color(image.color.r, image.color.g, image.color.b, 1f);
   }
}
