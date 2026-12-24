using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class ModalInitializer : MonoBehaviour
{
        [SerializeField] private Camera _blurringCamera;
        private Camera _ownedViewingCamera;

        private void Start()
        {
                RebindInScene();
        }

        public void RebindInScene()
        {
                var modalController = ModalController.Instance;
                if (modalController == null || _blurringCamera == null)
                {
                        return;
                }

                var previousCamera = _ownedViewingCamera != null
                        ? _ownedViewingCamera
                        : modalController.ModalViewingCamera;

                var cameraData = _blurringCamera.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData != null && cameraData.cameraStack != null)
                {
                        cameraData.cameraStack.RemoveAll(cam =>
                                cam == null ||
                                (_ownedViewingCamera != null && cam == _ownedViewingCamera) ||
                                (previousCamera != null && cam == previousCamera));
                }

                if (_ownedViewingCamera != null)
                {
                        var staleGo = _ownedViewingCamera.gameObject;
                        _ownedViewingCamera = null;
                        staleGo.SetActive(false);
                        Destroy(staleGo);
                }
                else if (previousCamera != null && previousCamera.transform.parent == transform)
                {
                        var staleGo = previousCamera.gameObject;
                        staleGo.SetActive(false);
                        Destroy(staleGo);
                }

                if (modalController.Pool != null &&
                    (!modalController.Pool.scene.IsValid() || modalController.Pool.scene != gameObject.scene))
                {
                        modalController.Pool = null;
                }

                modalController.InitInScene(
                        _blurringCamera.GetComponent<Volume>(),
                        _blurringCamera,
                        transform);
                _ownedViewingCamera = modalController.ModalViewingCamera;
                Logger.ValidInfo("Modal controller initialized in scene successfully!");
        }
}