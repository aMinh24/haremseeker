using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArenaRewardInformation : MonoBehaviour
{
   public void closeModal()
   {
      SoundManager.Instance.PlaySfx(SfxClips.Click);
      ModalController.Instance.CloseModal();
   }
}
