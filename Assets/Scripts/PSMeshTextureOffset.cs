using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DreamFuel
{
    public class PSMeshTextureOffset : MonoBehaviour
    {
        private ParticleSystemRenderer psr;
        public float mainTexSpeedX = 0.0f;
        public float mainTexSpeedY = 0.0f;
        public float trailSpeedX = 0.0f;
        public float trailSpeedY = 0.0f;
        // Start is called before the first frame update
        void Start()
        {
            psr = GetComponent<ParticleSystemRenderer>();
        }

        // Update is called once per frame
        void Update()
        {
            float mainOffsetX = Time.time * mainTexSpeedX;
            float mainOffsetY = Time.time * mainTexSpeedY;
            float trailOffsetX = Time.time * trailSpeedX;
            float trailOffsetY = Time.time * trailSpeedY;
            psr.material.SetTextureOffset("_MainTex", new Vector2(mainOffsetX, mainOffsetY));
            psr.trailMaterial.SetTextureOffset("_MainTex", new Vector2(trailOffsetX, trailOffsetY));
        }
    }
}
