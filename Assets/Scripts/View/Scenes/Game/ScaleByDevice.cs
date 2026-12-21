using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public class GameScaler : MonoBehaviour
    {
        public float ScaleAmountOnMobile = 1;
        [FormerlySerializedAs("ScaleAmountOnTablet")] public float ScaleAmountOnIpadTablet = 1;
        public float ScaleAmountOnNonIpadTablet = 1;

        private void Awake()
        {
            var deviceRatio = Common.GetAspectRatio();
            switch (deviceRatio)
            {
                case ScreenAspectRatio.iPadRatio4_3:
                    this.transform.localScale = Vector3.one * ScaleAmountOnIpadTablet;
                    break;
                case ScreenAspectRatio.StandardRatio16_9:
                    this.transform.localScale = Vector3.one * ScaleAmountOnNonIpadTablet;
                    break;
                default:
                    this.transform.localScale = Vector3.one * ScaleAmountOnMobile;
                    break;
            }
        }
    }
}