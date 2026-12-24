using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Color = UnityEngine.Color;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

public partial class Common
{
    public static string FormatMoney(int number)
    {
        return number.ToString("#,##0");
    }

    public static string FormatCurrency(int number)
    {
        var text = number.ToString("#,##0");

        var divider = number;

        var unitMaps = new List<string>() { "", "K", "M", "B" };
        var divisionCount = 0;

        while (divider >= 1000)
        {
            divider /= 1000;
            divisionCount += 1;
        }

        var divisor = (int)Math.Round(Math.Pow(1000f, divisionCount), 0); // if k -> 1000 || m -> 1000000; etc...
        var remainderInt = number % divisor;

        var reminderFormat = remainderInt.ToString();

        if (divisionCount > 0)
        {
            reminderFormat = reminderFormat.PadLeft(divisor.ToString().Length - 1, '0').Substring(0, 2); // e.g: 44 -> 044
            text = $"{divider},{reminderFormat}{unitMaps[divisionCount]}";
        }

        return text;
    }

    public static string FormatTextQuantity(string text, bool comparison)
    {
        var color = comparison ? "white" : "red";
        if (Logger.EnableVerboseLogs) print("color " + color);
        return $"<color={color}>{text}</color>";
    }

    public static string FormatTextMeshResource(
        int number,
        int requiredQuantity,
        bool shouldHighlightOnSatisfied = true,
        bool shouldHighlightOnDisatisfied = true)
    {
        var text = "";
        var color = "white";
        var requiredColor = "#F9DDA6"; // Mã màu F9DDA6
        if (Logger.EnableVerboseLogs) print($"number : {number}");

        if (number >= 1000)
        {
            var thousands = number / 1000;
            var remainder = (number % 1000) / 100;

            text = $"{thousands},{remainder}K";
        }
        else
        {
            text = number.ToString("#,##0");
        }

        if (number < requiredQuantity && shouldHighlightOnDisatisfied)
        {
            color = "red";
        }
        else if (number > requiredQuantity && shouldHighlightOnSatisfied)
        {
            color = "white";
        }

        var requiredText = "";
        if (requiredQuantity >= 1000)
        {
            var thousands = requiredQuantity / 1000;
            var remainder = (requiredQuantity % 1000) / 100;

            requiredText = $"<color={requiredColor}>{thousands},{remainder}K";
        }
        else
        {
            requiredText = $"<color={requiredColor}>{requiredQuantity}</color>";
        }

        //var requiredText = $"<color={requiredColor}>{requiredQuantity:#,##0}</color>";

        return $"<color={color}>{text}</color>/{requiredText}";
    }


    // public static string FormatTextMeshResource(
    //     int number,
    //     int requiredQuantity,
    //     bool shouldHighlightOnSatisfied = true,
    //     bool shouldHighlightOnDisatisfied = true)
    // {
    //     var text = number.ToString("#,##0");
    //     var color = "white";
    //     var requiredColor = "#F9DDA6"; // Mã màu F9DDA6
    //     if (number < requiredQuantity && shouldHighlightOnDisatisfied)
    //     {
    //         color = "red";
    //     }
    //     else if (number > requiredQuantity && shouldHighlightOnSatisfied)
    //     {
    //         color = "white";
    //         text = $"{requiredQuantity:#,##0}+";
    //     }
    //     var requiredText = $"<color={requiredColor}>{requiredQuantity:#,##0}</color>";
    //
    //     return $"<color={color}>{text}</color>/{requiredText}";
    // }

    public static List<GameObject> getChildrenByTag(GameObject gameObj, String tag)
    {
        var rs = new List<GameObject>();

        var t = gameObj.transform;


        for (var i = 0; i < t.childCount; i++)
        {
            if (t.GetChild(i).gameObject.tag == tag)
            {
                rs.Add(t.GetChild(i).gameObject);
            }
        }

        return rs;
    }
    public static GameObject duplicateObject(GameObject gameObject, Vector3? position = null, Transform parent = null)
    {
        var obj = Object.Instantiate(gameObject, position ?? Vector3.zero, Quaternion.identity);
        if (parent != null)
        {
            obj.transform.SetParent(parent);
            obj.transform.localPosition = position ?? gameObject.transform.localPosition;
        }

        obj.transform.localScale = gameObject.transform.localScale;

        return obj;
    }



    public static IEnumerator moveObject(GameObject obj, Vector3 target, float duration)
    {
        var speed = 9 / duration;
        float t = 0;
        while (obj.transform.position != target)
        {
            t += Time.deltaTime;
            obj.transform.position = Vector3.Lerp(obj.transform.position, target, Time.deltaTime * speed);
            if (t >= duration)
            {
                obj.transform.position = target;
                break;
            }

            yield return null;
        }
    }

    public static IEnumerator moveObjectEaseInOut(GameObject obj, Vector3 targetPos, float duration)
    {
        var startPos = obj.transform.position;
        var timePassed = 0f;

        while (timePassed < duration)
        {
            var factor = timePassed / duration;
            factor = Mathf.SmoothStep(0, 1, factor);
            obj.transform.position = Vector3.Lerp(startPos, targetPos, factor);
            timePassed += Time.deltaTime;
            if (Vector3.Distance(obj.transform.position, targetPos) < 0.001f)
                break;

            yield return null;
        }

        obj.transform.position = targetPos;
    }


    public static IEnumerator AnimateOpacityObject(
        GameObject obj, float fromOpacity, float targetOpacity, float duration, float? postDelay = null)
    {
        if (GameConfig.ShouldSkipVisual)
        {
            setObjOpacity(obj, targetOpacity);
            yield break;
        }
        var currentValue = fromOpacity;

        DOTween.To(() => currentValue, x => currentValue = x, targetOpacity, duration)
            .OnUpdate(() => { setObjOpacity(obj, currentValue); });
        yield return new WaitForSeconds(postDelay ?? duration);
    }


    public static void setObjOpacity(GameObject gameObject, float opacity)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            var color = spriteRenderer.color;
            color.a = opacity;
            spriteRenderer.color = color;
        }

        var textObj = gameObject.GetComponent<Text>();
        if (textObj != null)
        {
            var color = textObj.color;
            color.a = opacity;
            textObj.color = color;
        }

        var textMeshObj = gameObject.GetComponent<TextMeshProUGUI>();
        if (textMeshObj != null)
        {
            var color = textMeshObj.color;
            color.a = opacity;
            textMeshObj.color = color;
        }

        // var translucentImg = gameObject.GetComponent<TranslucentImage>();
        // if (translucentImg != null)
        // {
        //     var color = translucentImg.color;
        //     color.a = opacity;
        //     translucentImg.color = color;
        // }

        var image = gameObject.GetComponent<Image>();
        if (image != null)
        {
            var color = image.color;
            color.a = opacity;
            image.color = color;
        }

        var renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            foreach (var material in renderer.materials)
            {
                if (material.HasColor("FrontColor_"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxFrontColor"))
                        material.SetColor("_MaxFrontColor", material.GetColor("FrontColor_"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxFrontColor").a);
                    var prevColor = material.GetColor("FrontColor_");
                    material.SetColor("FrontColor_", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasColor("BackColor_"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxBackColor"))
                        material.SetColor("_MaxBackColor", material.GetColor("BackColor_"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxBackColor").a);
                    var prevColor = material.GetColor("BackColor_");
                    material.SetColor("BackColor_", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasColor("_TintColor"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxTintColor"))
                        material.SetColor("_MaxTintColor", material.GetColor("_TintColor"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxTintColor").a);
                    var prevColor = material.GetColor("_TintColor");
                    material.SetColor("_TintColor", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }

                if (material.HasFloat("_Opacity"))
                {
                    // Save max opacity to its own material
                    if (!material.HasFloat("_MaxOpacity"))
                        material.SetFloat("_MaxOpacity", material.GetFloat("_Opacity"));
                    else opacity = Math.Clamp(opacity, 0, material.GetFloat("_MaxOpacity"));
                    material.SetFloat("_Opacity", opacity);
                }

                if (material.HasFloat("_Alpha"))
                {
                    // Save max opacity to its own material
                    if (!material.HasFloat("_MaxAlpha"))
                        material.SetFloat("_MaxAlpha", material.GetFloat("_Alpha"));
                    else opacity = Math.Clamp(opacity, 0, material.GetFloat("_MaxAlpha"));
                    material.SetFloat("_Alpha", opacity);
                }

                if (material.HasColor("_Color"))
                {
                    // Save max opacity to its own material
                    if (!material.HasColor("_MaxColor"))
                        material.SetColor("_MaxColor", material.GetColor("_Color"));
                    else opacity = Math.Clamp(opacity, 0, material.GetColor("_MaxColor").a);
                    var prevColor = material.GetColor("_Color");
                    material.SetColor("_Color", new Color(
                        prevColor.r,
                        prevColor.g,
                        prevColor.b,
                        opacity));
                }
            }
        }

        var skeletonGraphic = gameObject.GetComponent<SkeletonGraphic>();
        if (skeletonGraphic != null)
        {
            var color = skeletonGraphic.color;
            color.a = opacity;
            skeletonGraphic.color = color;
        }

        var skeletonAnim = gameObject.GetComponent<SkeletonAnimation>();
        if (skeletonAnim != null && skeletonAnim.skeleton != null)
        {
            skeletonAnim.skeleton.A = opacity;
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjOpacity(gameObject.transform.GetChild(i).gameObject, opacity);
        }
    }

    [Obsolete]
    public static void setParticleSystemOpacity(GameObject gameObject, float opacity)
    {
        var particleSystem = gameObject.GetComponent<ParticleSystem>();
        var psRenderer = gameObject.GetComponent<ParticleSystemRenderer>();

        if (particleSystem != null && psRenderer != null && psRenderer.enabled)
        {

            var maxOpacity = 1.0f;
            if (gameObject.name.Contains(".::."))
            {
                maxOpacity = float.Parse(gameObject.name.Split(".::.")[1]);
            }
            else
            {
                maxOpacity = particleSystem.startColor.a;
                gameObject.name = gameObject.name + ".::." + maxOpacity;
            }

            var color = particleSystem.startColor;
            color.a = maxOpacity * opacity;
            particleSystem.startColor = color;
        }




        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setParticleSystemOpacity(gameObject.transform.GetChild(i).gameObject, opacity);
        }
    }

    public static void setObjColor(GameObject gameObject, Color color)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjColor(gameObject.transform.GetChild(i).gameObject, color);
        }
    }



    public static void setObjMontionBlur(GameObject gameObject, float blur = 0.125f, float alpha = 0.5f,
        float angle = 0.25f)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.material.shader = Shader.Find("2DShaderCollection/MotionBlurFast");
            spriteRenderer.material.SetFloat("_MotionBlurFast_Angle_1", angle);
            spriteRenderer.material.SetFloat("_MotionBlurFast_Distance_1", blur * 16.0f);
            spriteRenderer.material.SetFloat("SpriteFade", alpha);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjMontionBlur(gameObject.transform.GetChild(i).gameObject, blur, alpha, angle);
        }
    }

    public static void setObjTintColor(GameObject gameObject, float alpha = 1, float white = 0)
    {
        var spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            var color = new Color(1, 1, 1, alpha);
            var black = new Color(white, white, white, 1);
            foreach (var item in spriteRenderer.materials)
            {
                item.shader = Shader.Find("Spine/Skeleton Tint");
                item.SetInt("_StraightAlphaInput", 1);
                item.SetColor("_Color", color);
                item.SetColor("_Black", black);
            }
        }

        var image = gameObject.GetComponent<Image>();
        if (image != null)
        {
            var color = new Color(1, 1, 1, alpha);
            var black = new Color(white, white, white, 1);
            image.material.shader = Shader.Find("Spine/Skeleton Tint");
            image.material.SetInt("_StraightAlphaInput", 1);
            image.material.SetColor("_Color", color);
            image.material.SetColor("_Black", black);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setObjTintColor(gameObject.transform.GetChild(i).gameObject, alpha, white);
        }
    }
    public static Color hexColor(string hex, float alpha = 1.0f)
    {
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        if (hex.Length != 6) throw new Exception("Color not valid");

        return new Color(
            int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber) / 255.0f,
            int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber) / 255.0f,
            int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber) / 255.0f,
            alpha);
    }

    public static void SetRectTransformLeft(RectTransform rt, float left)
    {
        rt.offsetMin = new Vector2(left, rt.offsetMin.y);
    }

    public static void SetRectTransformRight(RectTransform rt, float right)
    {
        rt.offsetMax = new Vector2(-right, rt.offsetMax.y);
    }

    public static void SetRectTransformTop(RectTransform rt, float top)
    {
        rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
    }

    public static void SetRectTransformBottom(RectTransform rt, float bottom)
    {
        rt.offsetMin = new Vector2(rt.offsetMin.x, bottom);
    }


    public static IEnumerator initEffectSpine(SkeletonDataAsset ds, Transform parentTransform = null,
        Vector3? scale = null, float offsetY = 0, float offsetX = 0, float delayDestroy = 1.2f,
        String layerName = "Popup", int sortingOrder = 0, Transform customPosition = null)
    {
        var spine = new SpineAnimator(ds, parentTransform);
        spine.skeletonAnimation.gameObject.transform.position =
            (customPosition is null ? parentTransform.position : customPosition.position) +
            new Vector3(offsetX, offsetY);
        if (scale.HasValue) spine.skeletonAnimation.gameObject.transform.localScale = scale.Value;
        spine.SetLayerSortingOrder(layerName, sortingOrder);
        spine.SetAnimation(0, false);
        spine.Reload();

        yield return new WaitForSeconds(delayDestroy);
        spine.StopAnimation();
        spine.Destroy();
        spine = null;
    }



    public static IEnumerator CoutdownTimeRemainToward(TextMeshProUGUI text, string Desc, Action callback)
    {
        while (true)
        {
            DateTime now = VietnamTimeZone;
            DateTime midnight = now.Date.AddDays(1);
            TimeSpan timeUntilMidnight = midnight - now;

            while (timeUntilMidnight.TotalSeconds > 0)
            {
                int hoursLeft = timeUntilMidnight.Hours;
                int minutesLeft = timeUntilMidnight.Minutes;
                int secondsLeft = timeUntilMidnight.Seconds;

                string timeString = string.Format("{0:D2}:{1:D2}:{2:D2}",
                    hoursLeft,
                    minutesLeft,
                    secondsLeft);

                text.text = Desc + timeString;

                yield return new WaitForSeconds(1f);

                now = VietnamTimeZone;
                timeUntilMidnight = midnight - now;
            }
            callback?.Invoke();
            yield return null;
        }
    }
    public static IEnumerator initEffectObject(
        GameObject srcObj,
        Transform parentTransform = null,
        Vector3? scale = null,
        float offsetY = 0,
        float offsetX = 0,
        float delayDestroy = 1.2f,
        string layerName = null,
        string sortingOrder = null,
        Transform customPosition = null,
        float initDelay = 0,
        bool isLooped = false,
        float fadeInDuration = 0.2f,
        float fadeOutDuration = 0.2f,
        Action<GameObject> onInitialized = null,
        Action<GameObject> onAfterSpawn = null
        )
    {
        if (srcObj == null) yield break;

        yield return new WaitForSeconds(initDelay);
        var obj = duplicateObject(srcObj);
        var zPos = obj.transform.position.z;

        if (parentTransform != null) obj.transform.SetParent(parentTransform);

        obj.gameObject.transform.position =
            (customPosition == null
                ? new Vector3(parentTransform.position.x, parentTransform.position.y, zPos)
                : customPosition.position) + new Vector3(offsetX, offsetY);

        var finalScale = scale ?? new Vector3(1, 1, 1);
        obj.gameObject.transform.localScale = finalScale;
        if (layerName != null) SetSortingLayer(obj, layerName, sortingOrder, null);
        obj.SetActive(true);
        yield return Common.AnimateOpacityObject(obj, 0, 1, fadeInDuration);
        onAfterSpawn?.Invoke(obj);
        if (isLooped)
        {
            onInitialized?.Invoke(obj);
            yield break;
        }

        yield return new WaitForSeconds(delayDestroy);
        yield return AnimateOpacityObject(obj, 1f, 0, fadeOutDuration);
        obj.SetActive(false);
        MonoBehaviour.Destroy(obj);
    }

    public static Vector3 mousePosition()
    {
        var mp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Logger.Info("(tung) -> mousePosition", mp.ToString());
        return new Vector3(mp.x, mp.y);
    }

    public static void SetSortingLayer(GameObject gameObject, int sortingOrder)
    {
        SetSortingLayer(gameObject, null, sortingOrder.ToString(), null);
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName)
    {
        SetSortingLayer(gameObject, layerName, null, null);
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName, int sortingOrder)
    {
        SetSortingLayer(gameObject, layerName, sortingOrder.ToString(), null);
    }

    public static void setSortingLayerOffset(GameObject gameObject, String layerName, int sortingOrderOffset)
    {
        SetSortingLayer(gameObject, layerName, null, sortingOrderOffset.ToString());
    }

    public static void SetSortingLayer(GameObject gameObject, String layerName, String sortingOrder,
        String sortingOrderOffset)
    {
        var psRenderer = gameObject.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            if (layerName != null) psRenderer.sortingLayerName = layerName;
            if (sortingOrder != null) psRenderer.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) psRenderer.sortingOrder += int.Parse(sortingOrderOffset);
        }

        var spRenderer = gameObject.GetComponent<SpriteRenderer>();
        if (spRenderer != null)
        {
            if (layerName != null) spRenderer.sortingLayerName = layerName;
            if (sortingOrder != null) spRenderer.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) spRenderer.sortingOrder += int.Parse(sortingOrderOffset);

        }

        var canvas = gameObject.GetComponent<Canvas>();
        if (canvas != null)
        {
            if (layerName != null) canvas.sortingLayerName = layerName;
            if (sortingOrder != null) canvas.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) canvas.sortingOrder += int.Parse(sortingOrderOffset);
        }

        var meshRender = gameObject.GetComponent<MeshRenderer>();
        if (meshRender != null)
        {
            if (layerName != null) meshRender.sortingLayerName = layerName;
            if (sortingOrder != null) meshRender.sortingOrder = int.Parse(sortingOrder);
            if (sortingOrderOffset != null) meshRender.sortingOrder += int.Parse(sortingOrderOffset);
        }

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            SetSortingLayer(gameObject.transform.GetChild(i).gameObject, layerName, sortingOrder, sortingOrderOffset);
        }
    }


    public static void setRenderLayer(GameObject gameObject, String layerName, bool applyChildren = true)
    {
        gameObject.layer = LayerMask.NameToLayer(layerName);

        if (!applyChildren) return;

        for (var i = 0; i < gameObject.transform.childCount; i++)
        {
            setRenderLayer(gameObject.transform.GetChild(i).gameObject, layerName);
        }
    }
    public static IEnumerator ShakeCamera(float shakingDuration, float delay = 0, int maxAmplitude = 15,
        Camera customCamera = null)
    {
        if (delay > 0) yield return new WaitForSeconds(delay);

        var remain = shakingDuration;
        var camera = customCamera == null ? Camera.main : customCamera;
        var pos = camera.transform.position;

        while (remain > 0)
        {
            camera.transform.position =
                new Vector3(pos.x + (random.Next(0, maxAmplitude) - random.Next(0, maxAmplitude)) / 100F, pos.y, pos.z);
            remain -= Time.deltaTime;
            yield return null;
            yield return new WaitUntil(() => Time.timeScale != 0);
        }

        camera.transform.position = pos;
    }
    [Obsolete]
    public static IEnumerator ShowParticleSystemObject(
        bool isShow,
        GameObject psObject,
        Transform parentTransform,
        string sortingLayerName,
        Vector3? position = null,
        string customName = "", Action<GameObject> onSpawned = null, Action onRemoved = null)
    {
        if (psObject == null) yield break;

        GameObject ebObj = null;
        var objName = "ParticleSystemTemp" + customName;
        if (isShow)
        {
            ebObj = duplicateObject(psObject, position, parentTransform);
            ebObj.name = objName;
            setSortingLayerOffset(ebObj, sortingLayerName, 3);
            setObjOpacity(ebObj, 0);
            onSpawned?.Invoke(ebObj);
        }
        else
        {
            ebObj = psObject;
        }

        if (ebObj is null) yield break;

        yield return AnimateOpacityObject(ebObj, isShow ? 0 : 1, !isShow ? 0 : 1, 0.5f, 0.2f);
        if (isShow) yield break;

        MonoBehaviour.Destroy(ebObj);
        onRemoved?.Invoke();
    }

    public static string RenderQuantityWithBoundary(int value, int max = 99, string postfix = "+")
    {
        if (value > max) return $"{max}+";
        return value.ToString();
    }
    private static int _cachedScreenWidth = -1;
    private static int _cachedScreenHeight = -1;
    private static ScreenAspectRatio _cachedAspectRatio = ScreenAspectRatio.StandardRatio16_9;
    private static bool _cachedIsTablet = false;

    public static ScreenAspectRatio GetAspectRatio()
    {
        var width = Screen.width;
        var height = Screen.height;
        if (width == _cachedScreenWidth && height == _cachedScreenHeight)
        {
            return _cachedAspectRatio;
        }

        _cachedScreenWidth = width;
        _cachedScreenHeight = height;

        if (Logger.EnableVerboseLogs) print(width + "x" + height);

        var screenRatio = height > 0 ? (float)width / height : 16f / 9f;

        const float tabletRatio = 4f / 3f;
        const float standardRatio = 16f / 9f;

        if (screenRatio <= tabletRatio + 0.1f)
        {
            _cachedAspectRatio = ScreenAspectRatio.iPadRatio4_3;
        }
        else if (screenRatio <= standardRatio + 0.1f)
        {
            _cachedAspectRatio = ScreenAspectRatio.StandardRatio16_9;
        }
        else
        {
            _cachedAspectRatio = ScreenAspectRatio.WideRatio195_9;
        }

        _cachedIsTablet = _cachedAspectRatio == ScreenAspectRatio.iPadRatio4_3;
        if (Logger.EnableVerboseLogs) Logger.ConditionalInfo("Is tablet?", isTrue: _cachedIsTablet);
        return _cachedAspectRatio;
    }

    public static bool IsTablet
    {
        get
        {
            if (Screen.width != _cachedScreenWidth || Screen.height != _cachedScreenHeight)
            {
                GetAspectRatio();
            }
            return _cachedIsTablet;
        }
    }

    public static List<List<int>> GetDeviceResolutions()
    {
        var ratio = Common.GetAspectRatio();
        var orgResolution = Common.gameConfig.OriginalResolution;
        var orgWidth = orgResolution.width;
        var orgHeight = orgResolution.height;
#if UNITY_STANDALONE
        var display = Display.main;
        if (display != null && display.systemWidth > 0 && display.systemHeight > 0)
        {
            orgWidth = display.systemWidth;
            orgHeight = display.systemHeight;
        }
#if UNITY_EDITOR
        if (orgWidth < 1920 || orgHeight < 1080)
        {
            orgWidth = 1920;
            orgHeight = 1080;
        }
#endif
#endif
        if (orgWidth <= 0 || orgHeight <= 0)
        {
            orgWidth = 1920;
            orgHeight = 1080;
        }
        switch (ratio)
        {
            default:
            case ScreenAspectRatio.iPadRatio4_3:
            case ScreenAspectRatio.WideRatio195_9:
            case ScreenAspectRatio.StandardRatio16_9:
                return new List<List<int>>() {
                    new List<int>(){(int)(orgWidth * (1024.0f / 1920.0f)), (int)(orgHeight * (1024.0f / 1920.0f))},
                    new List<int>(){(int)(orgWidth * (1152.0f / 1920.0f)), (int)(orgHeight * (1152.0f / 1920.0f))},
                    new List<int>(){(int)(orgWidth * (1280.0f / 1920.0f)), (int)(orgHeight * (1280.0f / 1920.0f))},
                    new List<int>(){(int)(orgWidth * (1366.0f / 1920.0f)), (int)(orgHeight * (1366.0f / 1920.0f))},
                    new List<int>(){(int)(orgWidth * (1600.0f / 1920.0f)), (int)(orgHeight * (1600.0f / 1920.0f))},
                    new List<int>(){orgWidth, orgHeight},
                };
        }

        return new List<List<int>>() {
            new List<int>(){1024, 576},
            new List<int>(){1152, 648},
            new List<int>(){1280, 720},
            new List<int>(){1366, 768},
            new List<int>(){1600, 900},
            new List<int>(){1920, 1080},
        };
    }
    public static bool CompareColor(Color color1, Color color2)
    {
        return color1.r == color2.r && color1.g == color2.g &&
                               color1.b == color2.b && color1.a == color2.a;
    }

    // Fix gameObject or Tutorial scale by canvas (tablet)
    public static void FixObjectScaleByCanvas(Canvas canvas, List<GameObject> objectsToScale)
    {
        var canvasScaler = canvas.GetComponent<CanvasScaler>();
        var knownX = new List<float> { 0.35f, 0.5f, 0.7f };
        var knownY = new List<float> { 0.8436202773f, 0.7843243614f, 0.7116951001f };
        var x = canvasScaler.matchWidthOrHeight;
        var result = 0.0f;
        var n = knownX.Count;

        for (var i = 0; i < n; i++)
        {
            var term = knownY[i];
            for (var j = 0; j < n; j++)
            {
                if (j != i)
                {
                    term = term * (x - knownX[j]) / (knownX[i] - knownX[j]);
                }
            }
            result += term;
        }

        foreach (var obj in objectsToScale)
        {
            obj.transform.localScale = new Vector3(result, result, result);
        }
    }
}
