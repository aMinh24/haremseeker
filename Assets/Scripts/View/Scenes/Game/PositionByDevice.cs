using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game
{
    public class GamePositioner : MonoBehaviour
    {
        public Vector2 LocalPosOnMobile = Vector2.zero;
        public Vector2 LocalPosOnIpadTablet = Vector2.zero;
        public Vector2 LocalPosOnNonIpadTablet = Vector2.zero;

        private void Awake()
        {
            var deviceRatio = Common.GetAspectRatio();
            switch (deviceRatio)
            {
                case ScreenAspectRatio.iPadRatio4_3:
                    this.transform.localPosition = Vector3.one * LocalPosOnIpadTablet;
                    break;
                case ScreenAspectRatio.StandardRatio16_9:
                    this.transform.localPosition = Vector3.one * LocalPosOnNonIpadTablet;
                    break;
                default:
                    this.transform.localPosition = Vector3.one * LocalPosOnMobile;
                    break;
            }
        }
    }
}