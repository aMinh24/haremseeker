using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class ResizeHelper: MonoBehaviour
{
    public int width = 0;
    public int height = 0;
    public float scale = 0;
	
    private void Start()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (width == 0 && height == 0 && scale == 0) return;
        try
        {
            var spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.enabled && spriteRenderer.sprite != null)
            {
                var texture = spriteRenderer.sprite.texture;
                spriteRenderer.sprite = ResizeSprite(texture);
            }
        }
        catch (Exception e) { Console.WriteLine(e); }

        try
        {
            var image = GetComponent<Image>();
            if (image != null && image.enabled && image.sprite != null)
            {
                var texture = image.sprite.texture;
                image.sprite = ResizeSprite(texture);
            }
        }
        catch (Exception e) { Console.WriteLine(e); }
        
		
        print("RuntimeResize done");
    }

    private Sprite ResizeSprite(Texture2D texture)
    {
        var newWidth = texture.width;
        var newHeight = texture.height;

        if (width > 0 && height > 0)
        {
            newWidth = width;
            newHeight = height;
        }
        else
        {
            newWidth = (int)(newWidth * scale);
            newHeight = (int)(newHeight * scale);
        }

        var newTexture = ResizeTexture(texture, newWidth, newHeight);

        var newSprite = Sprite.Create(newTexture, new Rect(0, 0, newWidth, newHeight), new Vector2(0.5f, 0.5f));

        return newSprite;
    }

    private static Texture2D ResizeTexture(Texture2D sourceTexture, int newWidth, int newHeight)
    {
        return GPUTextureScaler.Scaled(sourceTexture, newWidth, newHeight);
    }
}


public class GPUTextureScaler
{
    /// <summary>
    /// Returns a scaled copy of the given texture.
    /// </summary>
    /// <param name="src">Source texture to scale</param>
    /// <param name="width">Destination texture width</param>
    /// <param name="height">Destination texture height</param>
    /// <param name="mode">Filtering mode</param>
    public static Texture2D Scaled(Texture2D src, int width, int height, FilterMode mode = FilterMode.Trilinear)
    {
        RenderTexture rtt = _gpu_scale(src, width, height, mode);

        // Get rendered data back to a new texture
        Texture2D result = new Texture2D(width, height, TextureFormat.ARGB32, src.mipmapCount > 1);
        result.filterMode = mode;
        Graphics.CopyTexture(rtt, result);
        RenderTexture.ReleaseTemporary(rtt);

        return result;
    }

    /// <summary>
    /// Scales the texture data of the given texture.
    /// </summary>
    /// <param name="tex">Texture to scale</param>
    /// <param name="width">New width</param>
    /// <param name="height">New height</param>
    /// <param name="mode">Filtering mode</param>
    public static void Scale(Texture2D tex, int width, int height, FilterMode mode = FilterMode.Trilinear)
    {
        RenderTexture rtt = _gpu_scale(tex, width, height, mode);

        // Update the new texture
        tex.Reinitialize(width, height, tex.format, tex.mipmapCount > 1);
        tex.filterMode = mode;
        Graphics.CopyTexture(rtt, tex);
        RenderTexture.ReleaseTemporary(rtt);
    }

    // Internal utility that renders the source texture into the RTT - the scaling method itself.
    private static RenderTexture _gpu_scale(Texture2D src, int width, int height, FilterMode fmode)
    {
        // Using RTT for best quality and performance
        RenderTexture rtt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);

        // Set the RTT to render to it
        Graphics.SetRenderTarget(rtt);

        // Setup 2D matrix in range 0..1, so nobody needs to care about sizes
        GL.LoadPixelMatrix(0, 1, 1, 0);

        // Then clear & draw the texture to fill the entire RTT.
        GL.Clear(true, true, new Color(0, 0, 0, 0));
        Graphics.DrawTexture(new Rect(0, 0, 1, 1), src);

        return rtt;
    }
}

    