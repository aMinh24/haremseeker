using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RuneTile : MonoBehaviour
    {
        public Image unitImage;
        public Image terrainImage;
        public List<GameObject> unitStars;
        public List<GameObject> terrainStars;
        
        public event Action<RuneTile> OnSelect;
        private CardInfo _data;
        

        public CardInfo Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        private void Awake()
        {
        }

        private void Render()
        {
            SetSkulls(true, _data.unitShard.star);
            SetSkulls(false, _data.terrainShard.star);
            RenderCard();
        }

        public void Select()
        {
            OnSelect?.Invoke(this);
        }
        
        private void SetSkulls(bool isUnit, int stars)
        {
            if (stars == 3) return;
            var list = isUnit ? unitStars : terrainStars;
            list[2].SetActive(false);
            if (stars == 2) return;
            list[1].SetActive(false);
        }
        
        private void RenderCard()
        {
            StartCoroutine(Common.RenderRuneAvatar(_data.unitShard.icon, unitImage, (sprite) =>
            {
                unitImage.gameObject.SetActive(true);
                unitImage.color = Color.white;
            }));
            StartCoroutine(Common.RenderRuneAvatar(_data.terrainShard.icon, terrainImage, (sprite) =>
            {
                terrainImage.gameObject.SetActive(true);
                terrainImage.color = Color.white;
            }));

            SetSkulls(true, _data.unitShard.star);
            SetSkulls(false, _data.terrainShard.star);
        }
        
    }
}