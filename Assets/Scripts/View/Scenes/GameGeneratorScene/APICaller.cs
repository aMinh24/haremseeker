using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Generator
{
    public class File
    {
        public string filePath;
    }


    public class APICaller
    {

        public IEnumerator SendGetRequest(string url, string authToken = null,
            Action<string> onSuccess = null,
            Action<string> onFailed = null,
            Dictionary<string, string> headers = null)
        {
            OfflineNetworkGuard.Default.RecordBlocked(
                string.IsNullOrEmpty(url) ? "APICaller.SendGetRequest" : url,
                "HTTP GET disabled in offline mode");
            onFailed?.Invoke("Offline mode");
            yield break;
        }

        public IEnumerator SendPostRequest(
            string url,
            string bodyString,
            Action<string, UnityWebRequest> onSuccess = null,
            Action<string, UnityWebRequest> onFailed = null)
        {
            OfflineNetworkGuard.Default.RecordBlocked(
                string.IsNullOrEmpty(url) ? "APICaller.SendPostRequest" : url,
                "HTTP POST disabled in offline mode");
            onFailed?.Invoke("Offline mode", null);
            yield break;
        }

        public IEnumerator SendPostRequest(
            string url,
            string authToken = null,
            Dictionary<string, object> formData = null,
            Action<string, UnityWebRequest> onSuccess = null,
            Action<string, UnityWebRequest> onFailed = null,
            Dictionary<string, string> headers = null,
            bool shouldUseForm = false,
            string customContentType = "application/json",
            DownloadHandler customDownloadHandler = null)
        {
            OfflineNetworkGuard.Default.RecordBlocked(
                string.IsNullOrEmpty(url) ? "APICaller.SendPostRequest" : url,
                "HTTP POST disabled in offline mode");
            onFailed?.Invoke("Offline mode", null);
            yield break;
        }
    }

}