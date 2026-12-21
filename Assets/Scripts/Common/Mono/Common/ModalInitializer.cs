using System;
using UnityEngine;
using UnityEngine.Rendering;

public class ModalInitializer : MonoBehaviour
{
        [SerializeField] private Camera _blurringCamera;

        private void Start()
        {
                ModalController.Instance?.InitInScene(
                        _blurringCamera.GetComponent<Volume>(), 
                        _blurringCamera, 
                        this.transform);
                Logger.ValidInfo("Modal controller initialized in scene successfully!");
        }
}