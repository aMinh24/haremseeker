using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game;
using Game.Rougelike.Entities;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Random = System.Random;
using RegexMatch = System.Text.RegularExpressions.Match;

public partial class Common
{
    public static DateTime ParseToLocalTime(string timeString)
    {
        // Get the current time zone information
        TimeZoneInfo localZone = TimeZoneInfo.Local;

        // Parse the time string with specified format (assuming US date format)
        DateTime parsedTime = DateTime.ParseExact(timeString, "MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

        var offsetInHours = localZone.GetUtcOffset(DateTime.Now).Hours;
        // Apply the timezone offset as a TimeSpan
        TimeSpan offset = TimeSpan.FromHours(offsetInHours);

        // If offset is positive, add it. If negative, subtract it.
        DateTime localTime = offsetInHours >= 0 ? parsedTime.AddHours(offsetInHours) : parsedTime.Subtract(offset);

        // Convert the adjusted time to local time zone
        return localTime;
    }

    public static String capitalizeFirstWord(string text)
    {
        TextInfo textInfo = CultureInfo.CurrentCulture.TextInfo;
        return textInfo.ToTitleCase(text);
    }
    public static int round(float number)
    {
        if (number >= 0) return round2(number);

        return -round2(-number);
    }
    public static int round2(float number)
    {
        if (number is > 0 and < 1) return 1;

        var rightNum = number - (int)number;
        return rightNum switch
        {
            > 0 and < 0.5f => (int)number,
            >= 0.5f and < 1 => (int)number + 1,
            _ => (int)number
        };
    }
    public static string substringBetween(string text, string start, string end, bool keepStartEndText = false)
    {
        var startIndex = text.IndexOf(start);
        var endIndex = text.LastIndexOf(end);

        if (!text.Contains(start) || !text.Contains(end)) return null;

        if (keepStartEndText)
            return text.Substring(startIndex, (endIndex + end.Length) - startIndex);
        return text.Substring(startIndex + start.Length, endIndex - (startIndex + start.Length));
    }
    public static bool HasPossibility(float percentage)
    {
        var value = Common.random.Next(0, 101);
        Logger.ConditionalInfo("HasPossibility", $"{value}/{percentage}", isTrue: value < percentage);
        return value < percentage;
    }
    public static String CensoreEmail(string email)
    {
        string textBeforeASign = null;
        string textAfterASign = null;
        try
        {
            var textArr = email.Split("@");
            textBeforeASign = textArr[0];
            textAfterASign = textArr[1];

        }
        catch (Exception)
        {
        }

        if (string.IsNullOrEmpty(textAfterASign) || string.IsNullOrEmpty(textBeforeASign)) return email;
        if (textBeforeASign.Length <= 3) return $"***@{textAfterASign}";
        var revealableSubtext = textBeforeASign.Substring(textBeforeASign.Length - 3);
        return $"***{revealableSubtext}@{textAfterASign}";
    }

    public static bool IsValidEmail(string email)
    {
        var trimmedEmail = email.Trim();

        if (trimmedEmail.EndsWith("."))
        {
            return false; // suggested by @TK-421
        }

        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == trimmedEmail;
        }
        catch
        {
            return false;
        }
    }
    private static TimeZoneInfo _vietnamTimeZone;
    public static DateTime VietnamTimeZone
    {
        get
        {
            if (_vietnamTimeZone == null)
            {
                _vietnamTimeZone = TimeZoneInfo.CreateCustomTimeZone("Vietnam Standard Time", new TimeSpan(7, 0, 0), "(GMT+07:00) Hanoi", "Vietnam Standard Time");
            }
            return TimeZoneInfo.ConvertTime(DateTime.UtcNow, _vietnamTimeZone); ;
        }
    }
    public static bool isValidUsername(string name)
    {
        var pattern = @"^[a-zA-Z0-9]+$";
        var regex = new Regex(pattern);
        if (!regex.IsMatch(name))
        {
            throw new Exception("Username can only contain letters and numbers");
        }


        // Prevent creating username with short length
        var MIN_LENGTH = 3;
        if (name.Length < MIN_LENGTH)
        {
            throw new Exception($"Username must have at least {MIN_LENGTH} characters");
        }

        // Prevent creating username with long length
        var MAX_LENGTH = 15;
        if (name.Length > MAX_LENGTH)
        {
            throw new Exception($"Username can only have at most {MAX_LENGTH} characters");
        }

        return true;
    }

    private static Random rng = new Random();

    public static List<T> Shuffle<T>(List<T> list)
    {
        var newList = new List<T>(list);
        var n = newList.Count;
        while (n > 1)
        {
            n--;
            var k = rng.Next(n + 1);
            (newList[k], newList[n]) = (newList[n], newList[k]);
        }

        return newList;
    }

    public static T Min<T>(List<T> list, Func<T, int> selector)
    {
        if (list == null) return default;
        if (list.Count == 0) return default;
        var min = list[0];
        for (var i = 1; i < list.Count; i++)
        {
            if (selector(list[i]) < selector(min)) min = list[i];
        }

        return min;
    }

    public static T Max<T>(List<T> list, Func<T, int> selector)
    {
        if (list == null) return default;
        if (list.Count == 0) return default;
        var max = list[0];
        for (var i = 1; i < list.Count; i++)
        {
            if (selector(list[i]) > selector(max)) max = list[i];
        }

        return max;
    }
    public static Dictionary<MapPos, T> ToMapPosDict<T>(Dictionary<string, T> dict)
    {
        var rs = new Dictionary<MapPos, T>();
        foreach (var (rawPos, value) in dict)
        {
            rs.Add(MapPos.FromString(rawPos), value);
        }

        return rs;
    }

    public static Dictionary<string, T> ToStringDict<T>(Dictionary<MapPos, T> dict)
    {
        var rs = new Dictionary<string, T>();
        foreach (var (pos, value) in dict)
        {
            rs.Add(pos.ToString(), value);
        }

        return rs;
    }

    public static TValue GetValueOrDefault<TKey, TValue>
        (Dictionary<TKey, TValue> dictionary, TKey key)
    {
        if (dictionary == null) return default;
        TValue ret;
        // Ignore return value
        dictionary.TryGetValue(key, out ret);
        return ret;
    }
    public static T PickFromList<T>(List<T> list)
    {
        return list.Count == 0 ? default : list.ElementAtOrDefault(random.Next(0, list.Count));
    }

    public static T PickFromEnum<T>(Type enumType)
    {
        var values = Enum.GetValues(enumType);
        var random = new Random();
        return (T)values.GetValue(random.Next(values.Length));
    }

    public static List<T> GetSampleFromList<T>(
        List<T> list,
        int elementsCount,
        bool canHaveDuplicated = false)
    {
        var rs = new List<T>();
        if (canHaveDuplicated)
        {
            for (var i = 0; i < elementsCount; i++)
            {
                rs.Add(list.ElementAt(random.Next(0, list.Count)));
            }
        }
        else
        {
            rs = list.OrderBy(arg => Guid.NewGuid()).Take(elementsCount).ToList();
        }
        return rs;
    }
    public static string secondTo_h_pString(int second)
    {
        var hours = second / 3600; // Lấy số giờ
        var minutes = (second % 3600) / 60; // Lấy số phút dư sau khi tính giờ
        var seconds = second % 60; // Lấy số giây dư sau khi tính phút

        var hoursText = hours == 0 ? "00" : hours.ToString();
        var minutesText = minutes == 0 ? "00" : minutes.ToString("00");
        var secondsText = seconds == 0 ? "00" : seconds.ToString("00");

        var timeString = string.Format("{0}h:{1}m:{2}s", hoursText, minutesText, secondsText);
        return timeString;
    }
    public static bool SmartRandom(int percent)
    {
        var result = percent >= random.Next(1, 101);
        return random.Next(2) == 0 ? result : !result;
    }
    public static string GetListOfStringInString(List<string> list)
    {
        return string.Join(",", list.ToArray());
    }

    public static DateTime GetFirstDayOfWeek(DateTime date)
    {
        var firstDay = (int)DayOfWeek.Monday;
        var currentDate = (date.DayOfWeek == DayOfWeek.Sunday) ? 7 : (int)date.DayOfWeek;

        var offset = firstDay - currentDate;
        var firstDate = date.AddDays(offset);

        // set time to 0
        var defaultFirstDate = new DateTime(firstDate.Year, firstDate.Month, firstDate.Day, 0, 0, 0);
        return defaultFirstDate;
    }

    public static DateTime GetLastDayOfWeek(DateTime date)
    {
        var lastDate = GetFirstDayOfWeek(date).AddDays(7);

        var defaultLastDate = new DateTime(lastDate.Year, lastDate.Month, lastDate.Day, 0, 0, 0);
        // print("defaultLastDate " + defaultLastDate);
        return defaultLastDate;
    }
    #region Sorting algorithms
    public static class Sorting
    { 
        // Swap function
        private static void Swap<T>(IList<T> arr, int i, int j) 
        {
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        
        #region Quick sort
        private static int Partition<T>(IList<T> arr, int low, int high, Func<T, T, bool> compare) 
        {
            T pivot = arr[high];
    
            // Index of smaller element and indicates the right position of pivot found so far
            int i = low - 1;

            // Traverse arr[low..high] and move all smaller elements to the left side
            for (int j = low; j <= high - 1; j++) {
                if (compare(arr[j], pivot)) {
                    i++;
                    Swap(arr, i, j);
                }
            }
    
            // Move pivot after smaller elements and return its position
            Swap(arr, i + 1, high);  
            return i + 1;
        }

        // The QuickSort function implementation
        public static void QuickSort<T>(IList<T> arr, int low, int high, Func<T, T, bool> compare)
        {
            if (low >= high) return;

            // pi is the partition return index of pivot
            int pi = Partition(arr, low, high, compare);

            QuickSort(arr, low, pi - 1, compare);
            QuickSort(arr, pi + 1, high, compare);
        }
        #endregion
    }
    #endregion

    #region Parse
    public static AttackActionType ParseAttackIndex(int attackIndex)
    {
        // Kiểm tra nếu attackIndex nằm trong phạm vi hợp lệ của enum
        if (Enum.IsDefined(typeof(AttackActionType), attackIndex))
        {
            return (AttackActionType)attackIndex;
        }
        else
        {
            // Trường hợp không hợp lệ, trả về giá trị mặc định (ví dụ: Normal)
            Debug.LogWarning($"Attack index {attackIndex} không hợp lệ! Trả về mặc định: Normal");
            return AttackActionType.Normal;
        }
    }

    

    #endregion
}

#region CUSTOM CLASSES

public class ReturnSet
{
    public bool result;
    public object data = null;

    public ReturnSet(bool rs, object dt)
    {
        result = rs;
        data = dt;
    }

    public ReturnSet(bool rs)
    {
        result = rs;
    }

    public static ReturnSet falseResult()
    {
        return new ReturnSet(false);
    }

    public static ReturnSet trueResult()
    {
        return new ReturnSet(true);
    }
}


public static class MyExtensions
{
    public static T Clone<T>(this T source)
    {
        var serialized = JsonConvert.SerializeObject(source);
        return JsonConvert.DeserializeObject<T>(serialized);
    }
    public static int Pow(this int bas, int exp)
    {
        return Enumerable
            .Repeat(bas, exp)
            .Aggregate(1, (a, b) => a * b);
    }
    public static void ScrollToTop(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 1);
    }

    public static bool IsAtStart(this ScrollRect scrollRect)
    {
        return scrollRect.horizontalNormalizedPosition <= 0.01f;
    }
    public static bool IsAtEnd(this ScrollRect scrollRect)
    {
        return scrollRect.horizontalNormalizedPosition >= 0.99f;
    }
    public static bool IsAtTop(this ScrollRect scrollRect)
    {
        return scrollRect.verticalNormalizedPosition <= 0.01f;
    }
    public static bool IsAtBottom(this ScrollRect scrollRect)
    {
        return scrollRect.verticalNormalizedPosition >= 0.99f;
    }
    public static void ScrollToStart(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 0);
    }
    public static void ScrollToEnd(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(1, 0);
    }
    public static void ScrollToBottom(this ScrollRect scrollRect)
    {
        scrollRect.normalizedPosition = new Vector2(0, 0);
    }
    public static void ScrollToTarget(
        this ScrollRect scrollRect,
        RectTransform contentPanel,
        RectTransform targetItem
    )
    {
        if (scrollRect.horizontal)
        {
            // Calculate the normalized position of the target item
            var contentWidth = contentPanel.rect.width;
            var targetPositionX = targetItem.localPosition.x; // Assuming left to right scrolling
            var viewportWidth = scrollRect.viewport.rect.width;
            var targetNormalizedPositionHorizontal = (targetPositionX - viewportWidth / 2) / (contentWidth - viewportWidth);

            // Clamp between 0 and 1
            targetNormalizedPositionHorizontal = Mathf.Clamp01(targetNormalizedPositionHorizontal);

            // Scroll to the target item
            scrollRect.horizontalNormalizedPosition = targetNormalizedPositionHorizontal;

            return;
        }

        if (scrollRect.vertical)
        {
            // Calculate the normalized position of the target item
            var contentHeight = contentPanel.rect.height;
            var targetPositionY = -(targetItem.localPosition.y); // Assuming top to bottom scrolling
            var viewportHeight = scrollRect.viewport.rect.height;
            var targetNormalizedPositionVertical = (targetPositionY - viewportHeight / 2) / (contentHeight - viewportHeight);

            // Clamp between 0 and 1
            targetNormalizedPositionVertical = Mathf.Clamp01(targetNormalizedPositionVertical);

            // Scroll to the target item
            scrollRect.verticalNormalizedPosition = 1 - targetNormalizedPositionVertical; // Invert if necessary depending on your setup

            return;
        }
    }
    public static int GetIdType(this string id)
    {
        // Use regular expression to extract numbers
        string result = Regex.Replace(id, "[^0-9]", "");

        // Convert the result to an integer
        if (int.TryParse(result, out int number))
        {
            return number;
        }
        return -1;
    }
    public static string ToFormattedItemDescription(this string text, Dictionary<string, string> replaceKeys, string localeKey = "en")
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        try
        {
            return text.ToFormattedItemDescription(false, replaceKeys, localeKey).Item1;
        }
        catch (Exception)
        {
            return text.ToFormattedItemDescription(false, replaceKeys).Item1;
        }
    }

    public static (string, Dictionary<string, object>) ToFormattedItemDescription(
        this string text,
        bool returnData = false,
        Dictionary<string, string> replaceKeys = null,
        string localeKey = "en")
    {
        const string statusFxRegex = @"<status: (.*?), (.*?)>";
        const string troopRegex = @"<troop: (.*?)>";
        const string statusFx2Regex = @"<status: (.*?)>";
        const string highlightTextRegex = @"\*([^*]+)\*";
        const string resourceRegex = @"<resource:\s*(\d+)\s*>";
        const string potionRegex = @"<potion:\s*(\d+)\s*>";
        var highlightedColor = GameConfig.HIGHLIGHT_COLOR;

        var statusFxs = new List<UnitStatus>();
        var resources = new List<ResourceDB>();
        var potions = new List<PotionData>();

        if (string.IsNullOrEmpty(text))
        {
            return (string.Empty, new Dictionary<string, object>()
            {
                {"statusFxs", statusFxs},
                {"resources", resources},
                {"potions", potions}
            });
        }

        // Replacing custom keys
        if(replaceKeys != null){
         foreach (var (var, value) in replaceKeys)
         {
            text = text.Replace($"({var})", value);
         }
        }

        // Replacing custom pattern
        // troop
        var troopMatches = Regex.Matches(text, troopRegex);
        foreach (RegexMatch match in troopMatches)
        {
            var unitId = match.Groups[1].ToString().ToId("T");
            var unit = Common.GetUnitEnemyTroopById(unitId);
            if (unit == null) continue;

            text = text.Replace(match.Value, $"<color={highlightedColor}>{unit.LocaleData[localeKey].name}</color>");
        }
        var statusFx2Matches = Regex.Matches(text, statusFx2Regex);
        foreach (RegexMatch match in statusFx2Matches)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = Common.GetUnitStatusById(statusId);
            if (status == null) continue;

            statusFxs.Add(status);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{status.LocaleData[localeKey].name}</color>");
        }
        // Status FX
        var statusFxMatches = Regex.Matches(text, statusFxRegex);
        foreach (RegexMatch match in statusFxMatches)
        {
            var statusId = match.Groups[1].ToString().ToId("F");
            var status = Common.GetUnitStatusById(statusId);
            if (status == null) continue;

            statusFxs.Add(status);
            var textTurn = localeKey switch
            {
                "en" => "Turns",
                "es" => "Turnos",
                "fr" => "Tours",
                "ru" => "Ходы",
                "vi" => "Lượt",
                "zh" => "回合",
                
                _ => "Turns"
            };
            text = text.Replace(match.Value, $"<color={highlightedColor}>{status.LocaleData[localeKey].name}</color> ({match.Groups[2].Value} {textTurn})");
        }

        // Resource
        var resourceMatches = Regex.Matches(text, resourceRegex);
        foreach (RegexMatch match in resourceMatches)
        {
            var resource = Common.gameConfig.Resources.FirstOrDefault(s => s.id == match.Groups[1].ToString().ToId("R"));
            if (resource == null) continue;

            resources.Add(resource);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{Common.GetResourceName(resource.id)}</color>");
        }

        // Potion
        var potionMatches = Regex.Matches(text, potionRegex);
        foreach (RegexMatch match in potionMatches)
        {
            var potion = Common.gameConfig.RougelikeItems.Potions.FirstOrDefault(s => s.id == match.Groups[1].ToString().ToId("RP"));
            if (potion == null) continue;

            potions.Add(potion);

            text = text.Replace(match.Value, $"<color={highlightedColor}>{potion.LocaleData[localeKey].name}</color>");
        }

        return (Regex.Replace(text, highlightTextRegex, $"<color={highlightedColor}>$1</color>"), new Dictionary<string, object>()
        {
            {"statusFxs", statusFxs},
            {"resources", resources},
            {"potions", potions}
        });
    }

    public static string ToId(this string numberAsString, string prefix = "?")
    {
        return int.TryParse(numberAsString, out int number)
            ? $"{prefix}-{number:D2}"
            : null;
    }

    public static T ToObject<T>(this object obj)
    {
        if (obj == null) return default(T);
        return JsonConvert.DeserializeObject<T>(obj.ToString());
    }
    public static float ToFloat(this object obj, float defaultValue = 0)
    {
        if (float.TryParse(obj.ToString(), out float floatValue))
        {
            // Parsing successful, floatValue now contains the float value
            return floatValue;
        }
        else
        {
            // Parsing failed, use a default value
            return defaultValue;
        }
    }

    public static int ToInt(this object obj, int defaultValue = 0)
    {
        if (int.TryParse(obj.ToString(), out int intValue))
        {
            // Parsing successful, intValue now contains the float value
            return intValue;
        }
        else
        {
            // Parsing failed, use a default value
            return defaultValue;
        }
    }

    public static List<T> FindDifference<T>(this List<T> list1, List<T> list2, Func<T, T, bool> equalPredecate)
    {
        return list1.FindAll(el1 => !list2.Any(el2 => equalPredecate(el1, el2)));
    }
    public static string ToValidFileName(this string fileName) => Path.GetInvalidFileNameChars().Aggregate(fileName, (f, c) => f.Replace(c, '_'));
    public static void ChangeShader(this SkeletonAnimation skeletonAnimation, Shader shader)
    {
        var originalMaterials = new List<Material>();
        if (skeletonAnimation.CustomMaterialOverride.Count == 0)
        {
            var atlasAssets = skeletonAnimation.GetComponent<SkeletonRenderer>().skeletonDataAsset.atlasAssets;
            for (var i = 0; i < atlasAssets.Length; i++)
            {
                foreach (var atlasMaterial in atlasAssets[i].Materials)
                {
                    skeletonAnimation.CustomMaterialOverride.Add(atlasMaterial, atlasMaterial);
                    originalMaterials.Add(atlasMaterial);
                }
            }
        }
        else
        {
            foreach (var kvp in skeletonAnimation.CustomMaterialOverride)
            {
                originalMaterials.Add(kvp.Key);
            }
        }
        for (var i = 0; i < originalMaterials.Count; i++)
        {
            skeletonAnimation.CustomMaterialOverride[originalMaterials[i]] = new Material(originalMaterials[i]) { shader = shader };
        }
    }

    public static bool IsNumber(this string str)
    {
        int i;
        return int.TryParse(str, out i);
    }
    public static TValue GetValueOrDefault<TKey, TValue>
        (this Dictionary<TKey, TValue> dictionary, TKey key)
    {
        if (dictionary == null) return default;
        if (key == null) return default;
        // Ignore return value
        dictionary.TryGetValue(key, out var ret);
        return ret;
    }

    public static GameObject FindGameObject(this Transform transform, string objectName)
    {
        for (var i = 0; i < transform.childCount; i++)
        {
            var obj = transform.GetChild(i);
            if (obj.name != objectName) continue;
            return obj.gameObject;
        }

        return null;
    }

    public static List<GameObject> FindGameObjects(this Transform transform, string objectName)
    {
        var result = new List<GameObject>();
        for (var i = 0; i < transform.childCount; i++)
        {
            var obj = transform.GetChild(i);
            if (obj.name != objectName) continue;
            result.Add(obj.gameObject);
        }

        return result;
    }

    public static void MakeACopy(this RawImage obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static void MakeACopy(this SpriteRenderer obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static void MakeACopy(this MeshRenderer obj)
    {
        if (obj.material.name.Contains("_copied")) return;
        var material = new Material(obj.material);
        material.name += "_copied";
        obj.material = material;
    }

    public static string RemoveSpecialCharacters(this string str)
    {
        var sb = new StringBuilder();
        foreach (var c in str)
        {
            if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_')
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static readonly List<Transform> _layerTransformBuffer = new List<Transform>(128);

    public static void SetLayerRecursively(this GameObject go, int layerNumber, int? excludedLayerNumber = null)
    {
        if (go == null) return;
        _layerTransformBuffer.Clear();
        try
        {
            go.GetComponentsInChildren(true, _layerTransformBuffer);
            for (var i = 0; i < _layerTransformBuffer.Count; i++)
            {
                var trans = _layerTransformBuffer[i];
                if (trans == null) continue;
                var obj = trans.gameObject;
                var currentLayer = obj.layer;
                if (excludedLayerNumber.HasValue && excludedLayerNumber.Value == currentLayer) continue;
                if (currentLayer != layerNumber)
                {
                    obj.layer = layerNumber;
                }
            }
        }
        finally
        {
            _layerTransformBuffer.Clear();
        }
    }

    public static string Truncate(this string value, int maxChars)
    {
        return value.Length <= maxChars ? value : value.Substring(0, maxChars) + "...";
    }
    public static void ForceAdd<T1, T2>(
        this Dictionary<T1, T2> dictionary,
        T1 key,
        T2 value,
        bool shouldReplace = false)
    {
        if (dictionary.ContainsKey(key))
        {
            if (shouldReplace) dictionary[key] = value;
            return;
        }
        dictionary.Add(key, value);
    }
    public static void ForceRemove<T1, T2>(this Dictionary<T1, T2> dictionary, T1 key)
    {
        if (!dictionary.ContainsKey(key)) return;
        dictionary.Remove(key);
    }

    public static void ForceRemove<T>(this List<T> list, T element)
    {
        if (list.IndexOf(element) < 0) return;
        list.Remove(element);
    }

    public static void ForceAdd<T>(this List<T> list, T element)
    {
        if (list.IndexOf(element) > -1) return;
        list.Add(element);
    }

    public static void MoveItem<T>(this List<T> list, int oldIndex, int newIndex)
    {
        if (list == null || oldIndex < 0 || oldIndex >= list.Count || newIndex < 0 || newIndex >= list.Count)
        {
            return;
        }
        T item = list[oldIndex];
        list.RemoveAt(oldIndex);
        list.Insert(newIndex, item);
    }


    public static int AddLayerToLayerMask(this int layerMask, int layer)
    {
        return layerMask | 1 << layer;
    }

    public static int RemoveLayerFromLayerMask(this int layerMask, int layer)
    {
        return layerMask & ~(1 << layer);
    }

    public static void AddLayerToCullingMask(this Camera camera, int layer)
    {
        camera.cullingMask |= 1 << layer;
    }

    public static void RemoveLayerFromCullingMask(this Camera camera, int layer)
    {
        camera.cullingMask &= ~(1 << layer);
    }

    public static string Text(this LanguageKeys key, object[] parameters = null)
    {
        return LocalizationManager.GetLocalizedString(key, parameters: parameters);
    }
    public enum AnchorPreset
    {
        TopLeft, TopCenter, TopRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        BottomLeft, BottomCenter, BottomRight,
        StretchTop, StretchMiddle, StretchBottom,
        StretchLeft, StretchCenter, StretchRight,
        StretchAll
    }

    public static void SetAnchorPreset(this RectTransform rectTransform, AnchorPreset preset)
    {
        switch (preset)
        {
            case AnchorPreset.TopLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 1), new Vector2(0, 1));
                break;
            case AnchorPreset.TopCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                break;
            case AnchorPreset.TopRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 1), new Vector2(1, 1));
                break;
            case AnchorPreset.MiddleLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f));
                break;
            case AnchorPreset.MiddleCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                break;
            case AnchorPreset.MiddleRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f));
                break;
            case AnchorPreset.BottomLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(0, 0));
                break;
            case AnchorPreset.BottomCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0));
                break;
            case AnchorPreset.BottomRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0), new Vector2(1, 0));
                break;
            case AnchorPreset.StretchTop:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 1), new Vector2(1, 1));
                break;
            case AnchorPreset.StretchMiddle:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f));
                break;
            case AnchorPreset.StretchBottom:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(1, 0));
                break;
            case AnchorPreset.StretchLeft:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(0, 1));
                break;
            case AnchorPreset.StretchCenter:
                SetAnchorsAndPivot(rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1));
                break;
            case AnchorPreset.StretchRight:
                SetAnchorsAndPivot(rectTransform, new Vector2(1, 0), new Vector2(1, 1));
                break;
            case AnchorPreset.StretchAll:
                SetAnchorsAndPivot(rectTransform, new Vector2(0, 0), new Vector2(1, 1));
                break;
            default:
                Debug.LogWarning("Preset not implemented");
                break;
        }
    }

    private static void SetAnchorsAndPivot(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = anchorMin; // Set pivot to match the anchor for simplicity
    }

    public static IEnumerable<T> Replace<T>(this IEnumerable<T> enumerable, int index, T value)
    {
        int current = 0;
        foreach (var item in enumerable)
        {
            yield return current == index ? value : item;
            current++;
        }
    }
   
}

#endregion
