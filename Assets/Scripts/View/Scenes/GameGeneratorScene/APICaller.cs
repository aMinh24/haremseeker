using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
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
            // Create a UnityWebRequest object with the GET method
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                // Set the Authorization header if needed
                if (!string.IsNullOrEmpty(authToken))
                {
                    request.SetRequestHeader("Authorization", "Bearer " + authToken);
                }

                if (headers != null)
                {
                    foreach (var key in headers.Keys)
                    {
                        request.SetRequestHeader(key, headers[key]);
                    }
                }


                // Send the request and wait for a response
                yield return request.SendWebRequest();

                Debug.Log(request.url + " >>> " + request.downloadHandler?.text);

                // Check for errors
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("GET request failed: " + request.error);
                    onFailed?.Invoke(request.downloadHandler?.text);
                }
                else
                {
                    // Request was successful, do something with the response
                    Debug.Log("GET request successful: " + request.downloadHandler.text);
                    onSuccess?.Invoke(request.downloadHandler.text);
                }
            }
        }

        public IEnumerator SendPostRequest(
            string url,
            string bodyString,
            Action<string, UnityWebRequest> onSuccess = null,
            Action<string, UnityWebRequest> onFailed = null)
        {
            Logger.Info(url,  "Sending " + bodyString);

            var request = new UnityWebRequest(url, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(bodyString);
            request.uploadHandler = (UploadHandler) new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = (DownloadHandler) new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            
            // Check for errors
            
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("POST request failed: " + request.downloadHandler.text);
                onFailed?.Invoke("Error while downloading data", request);
            }
            else
            {
                Debug.Log("POST request successful: " + request.downloadHandler.data);
                onSuccess?.Invoke(request.downloadHandler.text, request);

            }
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
            // Create a form to send data in the request body
            WWWForm form = new WWWForm();

            // "app_id": "55e0053d-f86f-4c2b-b791-b1ba6d59a868",
            // "input_text": "Chào mừng đén với website của chúng tôi! Đây là trang web cung cấp một giải pháp văn bản thành giọng nói, trên cơ sở, nó hỗ trợ các doanh nghiệp xây dựng các hệ thống trung tâm cuộc gọi tự động, hệ thống thông báo công khai, trợ lý ảo, tin tức âm thanh, podcast, sách âm thanh và tường thuật phim.",
            // "voice_code": "hn_female_ngochuyen_full_48k-fhg",
            // "audio_type":"mp3",
            // "bitrate": 128,
            // "speed_rate": "1.0"
            if (formData != null)
            {
                foreach (var formDataKey in formData.Keys)
                {
                    if (formData[formDataKey] is int) form.AddField(formDataKey, (int)formData[formDataKey]);
                    else if (formData[formDataKey] is File)
                    {
                        var filePath = ((File)formData[formDataKey]).filePath;
                        byte[] fileData = System.IO.File.ReadAllBytes(filePath);
                        form.AddBinaryData(formDataKey, fileData, filePath, "application/octet-stream");
                    }
                    else form.AddField(formDataKey, formData[formDataKey].ToString());
                }
            }


            Debug.Log("Sending " + JsonConvert.SerializeObject(formData));
            using (UnityWebRequest request = shouldUseForm
                       ? UnityWebRequest.Post(url, form)
                       : UnityWebRequest.PostWwwForm(url, JsonConvert.SerializeObject(formData) ))
            {
                if (customDownloadHandler != null)
                {
                    request.downloadHandler = customDownloadHandler;
                }

                if (!string.IsNullOrEmpty(customContentType))
                {
                    request.SetRequestHeader("Content-Type", customContentType);
                }

                // Set the Authorization header if needed
                if (!string.IsNullOrEmpty(authToken))
                {
                    request.SetRequestHeader("Authorization", "Bearer " + authToken);
                }

                if (headers != null)
                {
                    foreach (var key in headers.Keys)
                    {
                        request.SetRequestHeader(key, headers[key]);
                    }
                }

                // Send the request and wait for a response
                yield return request.SendWebRequest();


                if (customDownloadHandler == null) Debug.Log(request.url + " >>> " + request.downloadHandler?.text);
                else Debug.Log(request.url + " >>> Data received");

                // Check for errors
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("POST request failed: " + request.error);
                    if (customDownloadHandler == null) onFailed?.Invoke(request.downloadHandler?.text, request);
                    else onFailed?.Invoke("Error while downloading data", request);
                }
                else
                {
                    Debug.Log("POST request successful: " + request.downloadHandler.data);
                    if (customDownloadHandler == null) onSuccess?.Invoke(request.downloadHandler?.text, request);
                    else onSuccess?.Invoke("Downloaded data", request);

                }
            }
        }
    }

}