using System;
using UnityEngine;

public class OpenBuildingSlotFx : MonoBehaviour
{
    public Action<GameObject> OnStopCallback;
    
    private void OnParticleSystemStopped()
    {
        OnStopCallback?.Invoke(gameObject);
    }
}
