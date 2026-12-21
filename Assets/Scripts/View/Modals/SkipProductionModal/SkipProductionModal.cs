using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Serialization;

public class SkipProductionModal : MonoBehaviour
{
    public struct SkipProgressData
    {
        public string userResourceId;
        public string slot;
        public string property;
        public int quantity;
        public int position;
        public string requireResourceId;
        public int requireAmount;
    }
    public enum ProductSkippingType
    {
        EggHatching,
        EggProducing,
        FrameProducing,
        IronProducing,
        RuneManifesting,
        BluePrintProducing
    }

    [SerializeField] private ProductSkippingType _productType;
    [SerializeField] private SkipSingleProgressModal _skipSingleProgressModal;
    [SerializeField] private SkipMultipleProgressModal _skipMultipleProgressModal;
    [HideInInspector] public float productionRate;
    public ProducingProgress CurrentProgress { get; set; }
    public SkipProgressData _currentSkipProgressData { get; private set; }

    public SkipProgressData CurrentSkipProgressData {
        get => _currentSkipProgressData;
        private set => _currentSkipProgressData = value;
    }

    public void OnPopupShowed(ProductSkippingType productType, 
        SkipProgressData skipProgressData, 
        Func<double> totalSecondsGetter,
        Func<int> quantityGetter,
        ProducingProgress producingProgress)
    {
        _productType = productType;
        CurrentSkipProgressData = skipProgressData;
        CurrentProgress = producingProgress;
        switch (_productType)
        {
            case ProductSkippingType.EggHatching: 
            case ProductSkippingType.EggProducing:
            case ProductSkippingType.FrameProducing: 
            {
                _skipMultipleProgressModal.gameObject.SetActive(false);
                _skipSingleProgressModal.gameObject.SetActive(true);
                _skipSingleProgressModal.DisplayData(_productType, totalSecondsGetter);
                break;
            }
            case ProductSkippingType.IronProducing:
            case ProductSkippingType.RuneManifesting:
            {
                _skipSingleProgressModal.gameObject.SetActive(false);
                _skipMultipleProgressModal.gameObject.SetActive(true);
                _skipMultipleProgressModal.DisplayData(totalSecondsGetter, quantityGetter);
                break;
            }
        }
    }

    public void OnCloseBtnClicked()
    {
        ClosePopup();
    }

    public async void ClosePopup(bool resetResource = false)
    {
        if (resetResource)
        {
           
            var buildingDataId = CurrentSkipProgressData.userResourceId;

            await BaseBuildingController.ReloadBuildingByIdAndResources(buildingDataId);
                await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>()
                {
                    ResourceCategories.Unit
                });
        }

        ModalController.Instance.CloseModal(gameObject);
    }
}
