using System;
using System.Collections;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;
using UnityEngine.UI;
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;

public partial class Common
{

    public static IEnumerator loadSprite(string image, SpriteLoadedDelegate spriteLoadedDelegate,
        string fallbackImage = null, bool shouldOverridePath = false, bool shouldOverrideFallbackPath = false)
    {
        yield return loadSprite(image, null, spriteLoadedDelegate, fallbackImage, shouldOverridePath, shouldOverrideFallbackPath);
    }

    public static IEnumerator loadSprite(string image, string data, SpriteLoadedDelegate spriteLoadedDelegate,
        string fallbackImage = null, bool shouldOverridePath = false, bool shouldOverrideFallbackPath = false)
    {

        Sprite[] spriteArray;
        Sprite sprite;
        var path = "Assets/Images/" + image;
        if (shouldOverridePath) path = image;
        var fallbackPath = "Assets/Images/" + fallbackImage;
        if (shouldOverrideFallbackPath) fallbackPath = fallbackImage;

        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            spriteArray = (Sprite[])handlerResult;
            sprite = spriteArray.First();
            spriteLoadedDelegate(image, data, sprite);
            yield break;
        }


        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<Sprite[]>(path);
        yield return handler;
        if (handler.Status == AsyncOperationStatus.Succeeded)
        {
            spriteArray = handler.Result;
            if (spriteArray != null && spriteArray.Length > 0)
            {
                sprite = spriteArray[0];
                // Set loaded handler
                _addressableGetter.Set(path, handler);
                spriteLoadedDelegate(image, data, sprite);
                yield break;
            }
        }
        Addressables.Release(handler);

        if (string.IsNullOrEmpty(fallbackImage))
        {
            yield break;
        }

        // Load fallback asset
        Logger.Info("Failed loading main. Loading fallback = ", fallbackPath);
        handler = Addressables.LoadAssetAsync<Sprite[]>(fallbackPath);
        yield return handler;
        if (handler.Status == AsyncOperationStatus.Succeeded)
        {
            spriteArray = handler.Result;
            sprite = spriteArray.First();
            // Set loaded handler
            _addressableGetter.Set(path, handler);
            spriteLoadedDelegate(image, data, sprite);
            yield break;
        }
        Addressables.Release(handler);

    }



    public static IEnumerator loadSkeleton(string asset, SkeletonLoadedDelegate skeletonLoadedDelegate, bool shouldPersistent = false)
    {
        yield return loadSkeleton(asset, null, skeletonLoadedDelegate, shouldPersistent);
    }

    public static IEnumerator loadSkeleton(string asset, string data, SkeletonLoadedDelegate spriteLoadedDelegate, bool shouldPersistent = false)
    {
        var path = "Assets/Spines/" + asset;

        if (asset.StartsWith("@")) path = asset[1..];

        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            spriteLoadedDelegate?.Invoke(path, data, ((SkeletonDataAsset[])handlerResult).Last());
            yield return ((SkeletonDataAsset[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<SkeletonDataAsset[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var skeletonArray = handler.Result;
        var skeleton = skeletonArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);
        spriteLoadedDelegate?.Invoke(asset, data, skeleton);

        yield return skeleton;
    }
    public static IEnumerator loadGameObject(string path, bool shouldPersistent = false)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            print("handlerResult " + handlerResult);
            yield return ((GameObject[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<GameObject[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var objectArray = handler.Result;
        var item = objectArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);

        yield return item;
    }

    public static IEnumerator loadSprite(string path, bool shouldPersistent = false)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            yield return ((Sprite[])handlerResult).Last();
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.LoadAssetAsync<Sprite[]>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        var objectArray = handler.Result;
        var item = objectArray.Last();
        _addressableGetter.Set(path, handler, shouldPersistent);

        yield return item;
    }

    private const float CleanAddressableCooldownSeconds = 30f;
    private static float _lastCleanAddressableTime = -CleanAddressableCooldownSeconds;

    public static void CleanAddressable()
    {
        var now = Time.realtimeSinceStartup;
        if (now - _lastCleanAddressableTime < CleanAddressableCooldownSeconds) return;
        _lastCleanAddressableTime = now;
        _addressableGetter.CleanUp();
    }

    public static IEnumerator SpawnPrefab(string path, Transform parent = null, Action<GameObject> onLoaded = null)
    {
        if (string.IsNullOrEmpty(path)) yield break;
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", path);
        handlerResult = _addressableGetter.Get(path);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            Logger.Info("has previous getter ", ((GameObject)handlerResult)?.name);
            onLoaded?.Invoke((GameObject)handlerResult);
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", path);
        var handler = Addressables.InstantiateAsync(path, parent);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }
        _addressableGetter.Set(path, handler);
        onLoaded?.Invoke(handler.Result);
    }

    public static IEnumerator SpawnPrefab(AssetReference assetReference, Transform parent = null, Action<GameObject> onLoaded = null)
    {
        object handlerResult = null;

        // Return previous from getter (if available)
        Logger.Info("Try loading main from pool = ", assetReference.AssetGUID);
        handlerResult = _addressableGetter.Get(assetReference.AssetGUID);
        if (handlerResult != null && handlerResult.ToString() != "null")
        {
            onLoaded?.Invoke((GameObject)handlerResult);
            yield break;
        }

        if ((bool)!assetReference?.RuntimeKeyIsValid())
        {
            yield break;
        }

        // Load main asset
        Logger.Info("Loading main = ", assetReference.AssetGUID);
        var handler = assetReference.InstantiateAsync(parent);
        yield return handler;

        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }

        _addressableGetter.Set(assetReference.AssetGUID, handler);
        onLoaded?.Invoke(handler.Result);
    }
    //khoa add
    public static IEnumerator SpawnPrefab(string path, Action<GameObject> onLoaded = null)
    {
        if (string.IsNullOrEmpty(path)) yield break;
        var handler = Addressables.LoadAssetAsync<GameObject>(path);
        yield return handler;
        if (handler.Status != AsyncOperationStatus.Succeeded)
        {
            Addressables.Release(handler);
            yield break;
        }
        onLoaded?.Invoke(handler.Result);
    }




    public static Texture2D resizeTexture(Texture2D texture2D, int targetWidth, int targetHeight)
    {
        var rt = new RenderTexture(targetWidth, targetHeight, 24);
        RenderTexture.active = rt;
        Graphics.Blit(texture2D, rt);
        var result = new Texture2D(targetWidth, targetHeight, TextureFormat.ARGB32, false);
        result.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
        result.Apply();
        result.name = texture2D.name;
        return result;
    }

    public static SkeletonDataAsset resizeDataAsset(SkeletonDataAsset dataAsset, int maxSize)
    {
        var newJson = dataAsset.skeletonJSON;
        var atlasAsset = (SpineAtlasAsset)dataAsset.atlasAssets[0];
        var newAtlas = atlasAsset.atlasFile;

        var mainMaterial = atlasAsset.PrimaryMaterial;
        var newTextures = new Texture2D[atlasAsset.MaterialCount];
        var newMaterials = new Material[atlasAsset.MaterialCount];

        for (var i = 0; i < atlasAsset.MaterialCount; i++)
        {
            var matTemp = atlasAsset.materials[i];
            var textureTemp = (Texture2D)matTemp.GetTexture("_MainTex");
            var newTexture = resizeTexture(textureTemp, maxSize, maxSize);
            newTexture.name = textureTemp.name;
            newTextures[i] = textureTemp;

            var newMaterial = new Material(Shader.Find(matTemp.shader.name));
            newMaterial.SetTexture("_MainTex", newTexture);
            newMaterial.name = matTemp.name;
            newMaterials[i] = newMaterial;
        }

        var runtimeAtlasAsset = SpineAtlasAsset.CreateRuntimeInstance(newAtlas, newMaterials, true);
        if (Logger.EnableVerboseLogs) Debug.Log("Skeleton resized!");
        return SkeletonDataAsset.CreateRuntimeInstance(newJson, runtimeAtlasAsset, true);
    }


    public static IEnumerator RenderAvatarByIndex(int index, Image renderingImage, Action cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";

        var path = $"avatar/users/avatar{index + 1}.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        },
        fallbackPath);
    }

    public enum AvatarFrameSize
    {
        SM,
        LG
    }

    public static IEnumerator RenderAvatarFrameByIndex(int index, Image renderingImage, AvatarFrameSize size = AvatarFrameSize.SM, Action cb = null)
    {
        var path = $"avatar/frames/{size.ToString().ToLower()}/avatar_frame_{index + 1}.png";
        print("path " + path);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        });
    }

    public static IEnumerator RenderBuilding(string imgUri, Image renderingImage, Action cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        yield return loadSprite(imgUri, (image, data, sprite) =>
        {
            renderingImage.sprite = sprite;
            cb?.Invoke();
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderRuneAvatar(string path, Image renderingImage = null, Action<Sprite> cb = null)
    {
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png");
    }

    public static IEnumerator RenderUnitAvatar(string unitId, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"avatar/units/{unitId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }

            cb?.Invoke(sprite);
        });
    }

    public static IEnumerator RenderRelic(string id, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.RELIC_IMG_PATH}/{id}.png";
        var originalColor = renderingImage.color;
        renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png", true);
        yield return null;
    }

    public static IEnumerator RenderEventBackground(string name, Image renderingImage, Action<Sprite> cb = null, bool shouldHideBeforeLoad = true)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.STORY_IMG_PATH}/{name}.png";
        var originalColor = renderingImage.color;
        if (shouldHideBeforeLoad) renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, shouldOverridePath: true);
        yield return null;
    }

    public static IEnumerator RenderPotion(string id, Image renderingImage, Action<Sprite> cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.POTION_IMG_PATH}/{id}.png";
        var originalColor = renderingImage.color;
        renderingImage.color = new Color(255, 255, 255, 0);
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
                renderingImage.color = Color.white;
            }

            cb?.Invoke(sprite);
        }, fallbackImage: "Runes/rune_null.png", shouldOverridePath: true);
        yield return null;

    }

    public static IEnumerator RenderEmpty(Image renderingImage)
    {
        var path = $"avatar/frame_avatar_empty.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
        });
    }
    public static IEnumerator RenderUnitSkill(string path, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {

            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderRoguelikeBlock(string blockPath, SpriteRenderer renderer)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.MAP_IMG_PATH}/{blockPath}.png"
            .Replace("///", "/")
            .Replace("//", "/");
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderer != null)
            {
                renderer.sprite = sprite;
            }
        }, shouldOverridePath: true);
    }

    public static IEnumerator RenderRoguelikeBlock(string blockPath, Image renderingImage = null, Action cb = null)
    {
        var path = $"{GameConfig.Roguelike.IMG_ROOT_PATH}/{GameConfig.Roguelike.MAP_IMG_PATH}/{blockPath}.png".Replace("//", "/");
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke();
        }, shouldOverridePath: true);
    }

    public static IEnumerator RenderUnitSkill(UnitSkill skill, Image renderingImage = null, Action<Sprite> cb = null)
    {
        // SYSTEM SET ICON SKILL BEFORE 22-03-2024
        /*switch ((SkillType)(skill.slot - 1))
        {
            case SkillType.Moon:
                yield return Common.RenderUnitSkill("UnitSkills/S-MOON.png", renderingImage, cb);
                break;
            case SkillType.Sun:
                yield return Common.RenderUnitSkill("UnitSkills/S-SUN.png", renderingImage, cb);
                break;
                
            default:
                yield return Common.RenderUnitSkill(skill.icon, renderingImage, cb);
                break;
        }*/

        // NEW WAY SET ICON SKILL
        yield return Common.RenderUnitSkill(skill.icon, renderingImage, cb);

    }

    public static IEnumerator RenderGear(string gearId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Gears/{gearId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    public static IEnumerator RenderGear(string gearId, SpriteRenderer renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Gears/{gearId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    private static string NormalizeResourceIconId(string resourceId)
    {
        if (string.IsNullOrEmpty(resourceId)) return resourceId;
        if (string.Equals(resourceId, "point", StringComparison.OrdinalIgnoreCase)) return "R-41";
        if (string.Equals(resourceId, "xp", StringComparison.OrdinalIgnoreCase)) return "xp";
        return resourceId;
    }
    public static IEnumerator RenderResourceIcon(string resourceId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"resourceIcons/{NormalizeResourceIconId(resourceId)}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }
    public static IEnumerator RenderResourceIcon(string resourceId, SpriteRenderer spriteRenderer, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"resourceIcons/{NormalizeResourceIconId(resourceId)}.png";
        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderBuildingIcon(string buildingId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"CityBlock/BuildingImg/{buildingId}.png";
        // print("path building "+ path);

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderElementIcon(string elementId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Common/icon_element_{elementId}.png";
        // print("path building "+ path);

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }

    public static IEnumerator RenderStatusFxIcon(string resourceId, Image renderingImage, Action<Sprite> cb = null)
    {
        var fallbackPath = $"avatar/frame_avatar_null.png";
        var path = $"Startus FX/{resourceId}.png";

        yield return loadSprite(path, (image, data, sprite) =>
        {
            if (renderingImage != null)
            {
                renderingImage.sprite = sprite;
            }
            cb?.Invoke(sprite);
        }, fallbackImage: fallbackPath);
    }


    public static Sprite GetSpriteFromSpriteAtlas(SpriteAtlas spriteAtlas, string spriteName)
    {
        if (spriteAtlas != null && !string.IsNullOrEmpty(spriteName))
        {
            // Get the sprite from the sprite atlas
            Sprite sprite = spriteAtlas.GetSprite(spriteName);

            // Check if the sprite is found
            if (sprite != null)
            {
                // Use the sprite (e.g., assign it to a SpriteRenderer)
                // print($"sprite getted {sprite.name}");
                return sprite;
            }
            else
            {
                Debug.LogWarning("Sprite not found in the sprite atlas: " + spriteName);
            }
        }
        else
        {
            Debug.LogWarning("Sprite atlas or sprite name is not assigned.");
        }

        return null;
    }

    #region Init load prefab from addressable

 
    /// <summary>
    /// Tải một Addressable prefab và gọi lại khi hoàn thành.
    /// </summary>
    /// <param name="modalReference">AssetReference của modal</param>
    /// <param name="onLoaded">Hàm callback được gọi khi asset tải thành công</param>
    public static void LoadObject(AssetReference modalReference, System.Action<GameObject> onLoaded)
    {
        modalReference.LoadAssetAsync<GameObject>().Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                onLoaded?.Invoke(handle.Result);
                if (Logger.EnableVerboseLogs) Debug.Log($"{modalReference.RuntimeKey} loaded successfully.");
            }
            else
            {
                Debug.LogError($"Failed to load {modalReference.RuntimeKey}.");
            }
        };
    }
    public static void ReleaseObject(AssetReference modalReference)
    {
        if (modalReference != null)
        {
            modalReference.ReleaseAsset();       // Giải phóng tài nguyên
            if (Logger.EnableVerboseLogs) Debug.Log($"{modalReference.RuntimeKey} released successfully.");
        }
    }
    #endregion
}
