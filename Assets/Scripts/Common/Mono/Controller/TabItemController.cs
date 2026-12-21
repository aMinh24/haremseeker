using System;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class TabItemController: MonoBehaviour
{
       [Header("Icon Quest")]
       public GameObject iconDotQuest ;
       
       [HideInInspector] public Action<TabItemController> onSelected = null;
       [Header("Frames")] public Image frame;        
       public Sprite defaultFrame;
       public Sprite activeFrame;
       [Header("Icon")] 
       public Image iconHolder;
       public Sprite defaultIconHolder;
       public Sprite activeIconHolder;
       [Header("Icon image")] 
       public Image iconImage;
       public Sprite defaultIcon;
       public Sprite activeIcon;

       [Header("Text")] 
       public TextMeshProUGUI title;
       
       public Color activeTextColor;
       public Color defaultTextColor;

       public VertexGradient activeGradientTextColor;
       public VertexGradient defaultGradientTextColor;
       [Header("Button")] public Button btnTab;
       [Header("Read only!!")] 
       [SerializeField, ReadOnly] public bool isSelected = false;
       
       private static readonly Color DefaultColor = new Color(0,0,0,0);
       private static readonly VertexGradient DefaultGradientColor = new VertexGradient(DefaultColor,DefaultColor,DefaultColor,DefaultColor);
       
       private void Awake()
       {
              frame = GetComponent<Image>();
              btnTab = GetComponent<Button>();
       }
       public void Select()
       {
              onSelected?.Invoke(this);
       }

       public void SetActiveIconQuest(bool isActive)
       {
              if (iconDotQuest!= null )
              { 
                  iconDotQuest.gameObject.SetActive(isActive);
              }
       }

       public void SetActive(bool isActive)
       {
              isSelected = isActive;
              
              if (frame!= null && activeFrame !=null && defaultFrame!=null)
              {
                      frame.sprite = isActive ? activeFrame : defaultFrame;
              }
              if (iconHolder != null && defaultIconHolder != null && activeIconHolder != null)
              {
                     iconHolder.sprite = isActive ? activeIconHolder : defaultIconHolder;
              }
              if (iconImage != null && defaultIcon != null && activeIcon != null)
              {
                     iconImage.sprite = isActive ? activeIcon : defaultIcon;
              }

              if (title != null && !activeGradientTextColor.Equals(DefaultGradientColor)  && !defaultGradientTextColor.Equals(DefaultGradientColor))
              {
                     title.colorGradient = isActive ? activeGradientTextColor : defaultGradientTextColor;
              }
       }

}
