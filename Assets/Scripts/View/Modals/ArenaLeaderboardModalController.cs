using UnityEngine;
using UnityEngine.UI;

public class ArenaLeaderboardModalController :MonoBehaviour
{
    public void Exit()
    {
        ModalController.Instance.CloseModal(gameObject);
    }
}