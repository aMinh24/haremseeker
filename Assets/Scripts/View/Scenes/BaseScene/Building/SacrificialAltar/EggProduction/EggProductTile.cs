using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Spine.Unity;
using HaremSeeker.Contracts;

public class EggProductTile : MonoBehaviour {
    public  Image resource;
    public ProgressBarController progressBar;
    public Image crackNotifyIcon;
    public EggHatchingState State  = EggHatchingState.Idle;
    public bool IsCoutingDown = false;
    public List<Sprite> eggSpriteByElementType = new List<Sprite>(5);
    [HideInInspector] public int slotPosition = -1;
    public Action<EggProductTile> OnSelect = null;
    public Action OnFinished = null;
    private float secondLeft = 0;
    private float totalSecondLeft = 0;
    public RpcResource ResourceData = null;

    public GameObject SelectFx;
    private bool _selectFxIsCustomized;
    
    private bool _isSelected;
    public bool IsSelected
    {
        get
        {
            return _isSelected;
        }
        set
        {
            _isSelected = value;
            
            // Set active frame
            SelectFx.gameObject.SetActive(value);
            // if (!_isSelected)
            // {
            //     foreach (Transform child in SelectFx.transform)
            //     {
            //         TrailRenderer trailRenderer;
            //         child.TryGetComponent(out trailRenderer);
            //         
            //         trailRenderer.Clear();
            //
            //     }
            // }
            
            if (!_selectFxIsCustomized)
            {
                CustomizeSelectFx();
            }
        }
    }

    private void CustomizeSelectFx()
    {
        // set scale
        SelectFx.transform.localScale = new Vector3(
            -2.2f,
            2.2f,
            2.2f
        );
        
        // // set render layer
        // SelectFx.TryGetComponent<Renderer>(out var renderer);
        // renderer.sortingLayerName = "Modals";
        // renderer.sortingOrder = 1;
        //
        // // set mask interaction
        // SelectFx.TryGetComponent<ParticleSystemRenderer>(out var psRenderer);
        // psRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        _selectFxIsCustomized = true;
    }

    private BuildingProductProgress _productProgress = null;
    public BuildingProductProgress ProductProgress {
        get => _productProgress;
        set {
            _productProgress = value;
            if (_productProgress == null) {
                State = EggHatchingState.Idle;
                return;
            };
            
            if (Common.gameConfig.ServerTime >= _productProgress.endTime ||
                (!string.IsNullOrEmpty(_productProgress.acquiredResourceId) &&
                 _productProgress.acquiredResourceQuantity > 0)) {
                State = EggHatchingState.Crackable;
                RefreshState();
                return;
            }
            
            State = EggHatchingState.Progressing; 
            RefreshState();
        }
    }
    
    private void RefreshState() {
        crackNotifyIcon.gameObject.SetActive(false);
        progressBar.gameObject.SetActive(false);

        switch (State) {
            case EggHatchingState.Progressing: {
                Logger.Info("RefreshState", JsonConvert.SerializeObject(_productProgress));
                progressBar.gameObject.SetActive(true);
                RunCountdown(_productProgress.startTime, _productProgress.endTime);
                break;
            }
            case EggHatchingState.Crackable: {
                crackNotifyIcon.gameObject.SetActive(true);
                break;
            }
        }
    }
    private void OnEnable() {
        // Prevent stopping counter-clockwise
        if (!IsCoutingDown || ProductProgress == null) return;
        RunCountdown(ProductProgress.startTime, ProductProgress.endTime);
    }
    private void Update() {
        if (IsCoutingDown) {
             if (secondLeft > 0)
            {
                secondLeft -= Time.deltaTime;
                progressBar.SetProgress(Mathf.Clamp((totalSecondLeft - secondLeft) / totalSecondLeft, 0, 1));
            }
            else
            {
                Logger.Info("Time has run out!");
                secondLeft = 0;
                IsCoutingDown = false;
                OnFinished?.Invoke();
            }
        }
    }

    private void RunCountdown(DateTime startedAt, DateTime finishedAt) {
        totalSecondLeft = (int)((finishedAt - startedAt).TotalSeconds);
        secondLeft = (int)((finishedAt - Common.gameConfig.ServerTime).TotalSeconds);
        IsCoutingDown = true;
    }
    public void Select()
    {
        if (IsSelected) return;
        
        OnSelect?.Invoke(this);
    }
    public void Render(RpcResource egg) {
        ResourceData = egg;
        resource.sprite =  eggSpriteByElementType.ElementAt((int) HachingEggController.GetElementTypeByEggId(egg.ResourceId));
    }

}