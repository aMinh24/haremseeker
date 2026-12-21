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
            StartCoroutine(IE_CheckNetworkSpeed(2f));
        }

        private IEnumerator IE_CheckNetworkSpeed(float delay = 0f)
        {
            yield return new WaitForSeconds(delay);
            Ping ping = new Ping(NetworkConstants.TEST_DNS);
            
            float startTime = Time.time;
            Logger.ValidInfo("HoaiNam", $"Ping {NetworkConstants.TEST_DNS}");
            while (!ping.isDone)
            {
                if (Time.time - startTime > NetworkConstants.TIME_OUT)
                {
                    NotifySlowNetwork(NetworkConstants.TIME_OUT);
                    yield break;
                }

//                Logger.ValidInfo("HoaiNam", $"Ping {NetworkConstants.TEST_DNS}: {Time.time - startTime}");
                yield return null;
            }
            if (ping.time >= NetworkConstants.TIME_OUT)
            {
                NotifySlowNetwork((float)ping.time);
            }
            else
            {
                Logger.ValidInfo("HoaiNam", $"Ping successful. Time: {ping.time}ms");
            }
        }

        private void NotifySlowNetwork(object data = null)
        {
            if (data is not float time) return;
            
            Logger.InvalidInfo("HoaiNam", $"Slow Network {time}");
            ModalController.Instance.ShowAlert(
                title: "Warning",
                message: "Slow Internet",
                okText: "I understand"
            );
        }

    }
}

