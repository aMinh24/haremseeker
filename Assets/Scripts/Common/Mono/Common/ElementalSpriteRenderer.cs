using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ElementalSpriteCollection
{
    public string id;
    public Sprite fireSprite;
    public Sprite earthSprite;
    public Sprite waterSprite;
    public Sprite windSprite;
    
}

public class ElementalSpriteRenderer : MonoBehaviour
{
    
    [SerializeField] private Sprite fire;
    [SerializeField] private Sprite earth;
    [SerializeField] private Sprite water;
    [SerializeField] private Sprite wind;

    [Header("Collections")]
    [SerializeField] private List<ElementalSpriteCollection> collections; 
    

    // Render Elemental Sprite with input id 
    public void RenderElemental(string collectionId, Image renderingImage, ElementType element,  Action onRendered = null)
    {
        var collection = collections.Find(c => c.id == collectionId);
        if (collection == null)
        {
            Logger.Error("ElementalSpriteRenderer: Collection not found");
            return;
        }
        
        Sprite selectedSprite = null; 
        switch (element)
        {
            case ElementType.Fire:
                selectedSprite = fire;
                break;
            case ElementType.Earth:
                selectedSprite = earth;
                break;
            case ElementType.Water:
                selectedSprite = water;
                break;
            case ElementType.Wind:
                selectedSprite = wind;
                break;
        }

        if (selectedSprite == null)
        {
            Logger.Error("ElementalSpriteRenderer: Selected Sprite not found");
            return;
        }
        
        renderingImage.gameObject.SetActive(true);
        renderingImage.sprite = selectedSprite;
        onRendered?.Invoke();
    }
    
    public void RenderElemental(Image renderingImage, int index, Action onRendered = null)
    {
        RenderElemental(renderingImage, (ElementType) index, onRendered);
    }
    
    public void RenderElemental(Image renderingImage, ElementType element, Action onRendered = null)
    {
        Sprite selectedSprite = null; 
        switch (element)
        {
            case ElementType.Fire:
                selectedSprite = fire;
                break;
            case ElementType.Earth:
                selectedSprite = earth;
                break;
            case ElementType.Water:
                selectedSprite = water;
                break;
            case ElementType.Wind:
                selectedSprite = wind;
                break;
        }

        if (selectedSprite == null)
        {
            Logger.Error("ElementalSpriteRenderer: Selected Sprite not found");
            return;
        }
        renderingImage.gameObject.SetActive(true);
        renderingImage.sprite = selectedSprite;
        onRendered?.Invoke();
    }
}