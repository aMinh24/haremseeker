using System.Linq;
using LeTai;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardArena : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _index;
    [SerializeField] private GameObject _getBtn;
    [SerializeField] private GameObject _checkIcon;
    [SerializeField] private Image _dotIcon;
    [SerializeField] private GameObject _vfx;
    [SerializeField] private Image _interface;
    [SerializeField] private TextMeshProUGUI _price;
    [SerializeField] private Sprite _enableDot;
    [SerializeField] private Sprite _disableDot;

    private void Start()
    {
        int modalSortingOrder = ModalController.Instance.OpeningModalConfigs.Last().modalInstance.GetComponent<Canvas>().sortingOrder;
        ParticleSystem[] particles = _vfx.GetComponentsInChildren<ParticleSystem>();
        foreach (ParticleSystem ps in particles)
        {
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = modalSortingOrder - 1;
        }
    }
    public void Reset()
    {
        _dotIcon.sprite = _disableDot;
        _index.color = new Color(0.9811321f, 0.7012692f, 0.4396583f, 1);
        _vfx.SetActive(false);
        _getBtn.SetActive(false);
        _checkIcon.SetActive(false);
        _price.color = Color.white;
        _interface.color = Color.white;
        _interface.gameObject.GetComponent<UnityEngine.UI.Outline>().enabled = true;
    }
    public void SetCanClaimReward()
    {
        _getBtn.SetActive(true);
        _vfx.SetActive(true);
        _dotIcon.sprite = _enableDot;
        _index.color = Color.white;
    }
    public void SetClaimedReward()
    {
        _checkIcon.SetActive(true);
        _getBtn.SetActive(false);
        _vfx.SetActive(false);
        _price.color = (0.4f * Color.white).WithA(1);
        _interface.color = (0.4f * Color.white).WithA(1);
        _interface.gameObject.GetComponent<UnityEngine.UI.Outline>().enabled = false;
        _dotIcon.sprite = _enableDot;
        _index.color = Color.white;
    }
}
