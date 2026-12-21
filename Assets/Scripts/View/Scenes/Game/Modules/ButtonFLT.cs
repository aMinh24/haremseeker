
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Game
{
    public enum ButtonFLTShape
    {
        HexagonalShape = 0,
        RectangleShape
    }


    public class ButtonFLT : MonoBehaviour
    {
        public String buttonText = "Enter here";
        public ButtonFLTShape buttonShape = ButtonFLTShape.HexagonalShape;
        public String sortingLayer = "HID";
        public int orderInLayer = 0;
        public bool enableMouseCursor = true;
        public bool mouseUpEvent = true;
        public bool enableClickSound = true;


        [Serializable]
        /// <summary>
        /// Function definition for a button click event.
        /// </summary>
        public class ButtonClickedEvent : UnityEvent
        {
        }

        // Event delegates triggered on click.
        [FormerlySerializedAs("onClick")] [SerializeField]
        private ButtonClickedEvent m_OnClick = new ButtonClickedEvent();

        //===================


        public ButtonClickedEvent onClick
        {
            get { return m_OnClick; }
            set { m_OnClick = value; }
        }

        private void Press()
        {
            if (enableClickSound) SoundManager.Instance.PlaySfx(SfxClips.Click);

            UISystemProfilerApi.AddMarker("Button.onClick", this);
            m_OnClick.Invoke();
        }

        //=============

        private void Start()
        {

            var button = transform.GetChild(0).gameObject;
            for (var i = 0; i < button.transform.childCount; i++)
            {
                var child = button.transform.GetChild(i).gameObject;

                if (child.name == "ButtonCanvas")
                {
                    var buttonCanvas = child.GetComponent<Canvas>();
                    buttonCanvas.sortingLayerName = sortingLayer;
                    buttonCanvas.sortingOrder = orderInLayer + 2;

                    var obj = child.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
                    obj.text = buttonText;
                }
                else
                {
                    for (var j = 1; j <= 2; j++)
                    {
                        var isShowButton = (int)buttonShape == j - 1;
                        if (child.name == "ButtonFrame" + j)
                        {
                            var buttonFrame = child.GetComponent<SpriteRenderer>();
                            buttonFrame.sortingLayerName = sortingLayer;
                            buttonFrame.sortingOrder = orderInLayer;
                            buttonFrame.gameObject.SetActive(isShowButton);
                        }
                        else if (child.name == "ButtonParticle" + j)
                        {
                            var particle = child.GetComponent<ParticleSystemRenderer>();
                            particle.sortingLayerName = sortingLayer;
                            particle.sortingOrder = orderInLayer + 1;
                            particle.gameObject.SetActive(isShowButton);
                        }
                    }
                }
            }
        }

        private void OnMouseOver()
        {
            if (!enableMouseCursor) return;
            MouseMgr.SetCursor(MouseCursorType.Hand);
        }

        private void OnMouseExit()
        {
            if (!enableMouseCursor) return;
            MouseMgr.SetCursor(MouseCursorType.Arrow);
        }



        private void OnMouseDown()
        {
            if (!mouseUpEvent) Press();
        }

        private void OnMouseUp()
        {
            if (mouseUpEvent) Press();
        }

        private Vector3 mousePosition()
        {
            var mp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            return new Vector3(mp.x, mp.y);
        }

    }

}