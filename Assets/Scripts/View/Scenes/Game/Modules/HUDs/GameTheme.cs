using System;
using System.Collections;
using System.Collections.Generic;
using Game.Interfaces;
using NaughtyAttributes;
using UnityEngine;

namespace Game.Managers
{
    public class GameTheme : MonoBehaviour, IGameComponent
    {   
        [SerializeField] private SpriteRenderer _bg;
        

        [Header("[DEBUG/TEST ONLY)]")]
        [SerializeField] private InGameMap _map;
        [SerializeField, ReadOnly] private GameObject _particle;


        public InGameMap CurrentMap => _map;

        public bool IsOk { get; private set; } = false;
        public GameHelper Helper { get; private set; }
        
        public IEnumerator Set(InGameMap map)
        {
            yield return GameResources.Instance.LoadGameMap(map);
            _map = map;
            
        }

        private void Awake()
        {
            _bg.gameObject.SetActive(false);
        }

        [Button]
        public void Init(GameHelper helper)
        {
            Helper = helper;
            _bg.gameObject.SetActive(true);
            _bg.sprite = GameResources.Instance.mapBg;
            
            if (GameSettingsController.Instance?.gameSettings?.graphicQuality != GraphicQuality.Normal)
            {
                if (_particle != null)
                {
                    Destroy(_particle);
                }
                // Fx
                _particle = Instantiate(GameResources.Instance.mapFx);
                Common.setSortingLayerOffset(_particle, "MapEffect", 0);
            }
            
            Logger.ValidInfo("THEME", "Loaded");
            IsOk = true;
        }
    }
}