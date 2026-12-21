using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpenBeta2Controller : MonoBehaviour
{
  public void CloseModal()
  {
    ModalController.Instance.CloseModal(this.gameObject);
  }
}
