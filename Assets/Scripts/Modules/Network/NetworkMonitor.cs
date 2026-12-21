using System;
using System.Collections;
using UnityEngine;


namespace Modules.Network
{
    public class NetworkMonitor : MonoBehaviour
    {
        #region Singleton
        public static NetworkMonitor Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        #endregion
        

        private void Start()
        {
            CheckNetworkSpeed();
        }

        public void CheckNetworkSpeed()
        {
            // Offline port: no outbound ICMP/DNS ping checks.
        }

        private IEnumerator IE_CheckNetworkSpeed(float delay = 0f)
        {
            yield break;
        }

        private void NotifySlowNetwork(object data = null)
        {
            // Offline port: disabled.
        }

    }
}

