using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HaremSeeker.PlayModeTests
{
    [Serializable]
    public struct CaptureStats
    {
        public int width;
        public int height;
        public int pinkPixelCount;
        public float pinkPixelRatio;
        public float nonBlackRatio;
        public int sampledDistinctColors;
        public bool isSolidColor;
        public string outputPath;
        public string cameraName;
        public int canvasCount;
        public int overlayCanvasesSwitched;
        public bool success;
        public string error;

        public override string ToString()
        {
            return $"CaptureStats(path={outputPath}, {width}x{height}, cam={cameraName}, " +
                   $"canvases={canvasCount}, overlaySwitched={overlayCanvasesSwitched}, " +
                   $"pink={pinkPixelCount} ({pinkPixelRatio:P4}), nonBlack={nonBlackRatio:P2}, " +
                   $"distinctColors={sampledDistinctColors}, solid={isSolidColor}, ok={success}, err={error})";
        }
    }

    public sealed class LogCaptureScope : IDisposable
    {
        private static readonly string[] NetworkErrorMarkers =
        {
            "SocketException",
            "WebException",
            "HttpRequestException",
            "Cannot resolve destination host",
            "Cannot connect to destination host",
            "Curl error",
            "Connection refused",
            "Network is unreachable",
            "Unable to connect",
            "server-dev.runeseeker.com",
            "rs-hcm.runeseeker.com"
        };

        private readonly object _lock = new object();
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _exceptions = new List<string>();
        private readonly List<string> _networkIssues = new List<string>();
        private readonly List<string> _allowlist;
        private bool _disposed;

        public LogCaptureScope(IEnumerable<string> allowlistSubstrings = null)
        {
            _allowlist = allowlistSubstrings != null
                ? allowlistSubstrings.Where(s => !string.IsNullOrEmpty(s)).ToList()
                : new List<string>();

            Application.logMessageReceivedThreaded += OnLogMessage;
        }

        public int ErrorCount
        {
            get
            {
                lock (_lock)
                {
                    return _errors.Count;
                }
            }
        }

        public int ExceptionCount
        {
            get
            {
                lock (_lock)
                {
                    return _exceptions.Count;
                }
            }
        }

        public int NetworkIssueCount
        {
            get
            {
                lock (_lock)
                {
                    return _networkIssues.Count;
                }
            }
        }

        public int TotalFailureCount
        {
            get
            {
                lock (_lock)
                {
                    return _errors.Count + _exceptions.Count;
                }
            }
        }

        public string[] Errors
        {
            get
            {
                lock (_lock)
                {
                    return _errors.ToArray();
                }
            }
        }

        public string[] Exceptions
        {
            get
            {
                lock (_lock)
                {
                    return _exceptions.ToArray();
                }
            }
        }

        public string[] NetworkIssues
        {
            get
            {
                lock (_lock)
                {
                    return _networkIssues.ToArray();
                }
            }
        }

        private void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            string message = condition ?? string.Empty;
            if (IsAllowlisted(message))
            {
                return;
            }

            string formatted = string.IsNullOrEmpty(stackTrace)
                ? $"[{type}] {message}"
                : $"[{type}] {message}\n{stackTrace}";

            lock (_lock)
            {
                if (type == LogType.Exception)
                {
                    _exceptions.Add(formatted);
                }
                else if (type == LogType.Error || type == LogType.Assert)
                {
                    _errors.Add(formatted);
                }

                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert || type == LogType.Warning)
                {
                    for (int i = 0; i < NetworkErrorMarkers.Length; i++)
                    {
                        if (message.IndexOf(NetworkErrorMarkers[i], StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _networkIssues.Add(formatted);
                            break;
                        }
                    }
                }
            }
        }

        private bool IsAllowlisted(string message)
        {
            for (int i = 0; i < _allowlist.Count; i++)
            {
                if (message.IndexOf(_allowlist[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public void Clear()
        {
            lock (_lock)
            {
                _errors.Clear();
                _exceptions.Clear();
                _networkIssues.Clear();
            }
        }

        public string FormatFailures(int maxItems = 20)
        {
            lock (_lock)
            {
                var sb = new StringBuilder();
                int shown = 0;

                if (_exceptions.Count > 0)
                {
                    sb.AppendLine($"Exceptions ({_exceptions.Count}):");
                    for (int i = 0; i < _exceptions.Count && shown < maxItems; i++, shown++)
                    {
                        sb.AppendLine($"  - {_exceptions[i]}");
                    }
                }

                if (_errors.Count > 0)
                {
                    sb.AppendLine($"Errors ({_errors.Count}):");
                    for (int i = 0; i < _errors.Count && shown < maxItems; i++, shown++)
                    {
                        sb.AppendLine($"  - {_errors[i]}");
                    }
                }

                if (_networkIssues.Count > 0)
                {
                    sb.AppendLine($"Network/Socket issues ({_networkIssues.Count}):");
                    for (int i = 0; i < _networkIssues.Count && shown < maxItems; i++, shown++)
                    {
                        sb.AppendLine($"  - {_networkIssues[i]}");
                    }
                }

                return sb.ToString();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            Application.logMessageReceivedThreaded -= OnLogMessage;
        }
    }

    public static class PlayModeTestHarness
    {
        private const string ErrorShaderName = "Hidden/InternalErrorShader";
        private const int DefaultCaptureWidth = 1920;
        private const int DefaultCaptureHeight = 1080;

        private struct CanvasSnapshot
        {
            public Canvas Canvas;
            public RenderMode RenderMode;
            public Camera WorldCamera;
            public float PlaneDistance;
            public int SortingLayerID;
            public int SortingOrder;
        }

        #region Reflection Helpers

        public static Type FindType(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return null;
            }

            Type direct = Type.GetType(fullName, false);
            if (direct != null)
            {
                return direct;
            }

            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            bool hasNamespace = fullName.IndexOf('.') >= 0;

            for (int i = 0; i < assemblies.Length; i++)
            {
                Assembly asm = assemblies[i];
                Type found = asm.GetType(fullName, false);
                if (found != null)
                {
                    return found;
                }
            }

            for (int i = 0; i < assemblies.Length; i++)
            {
                Type[] types;
                try
                {
                    types = assemblies[i].GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }
                catch
                {
                    continue;
                }

                if (types == null)
                {
                    continue;
                }

                for (int t = 0; t < types.Length; t++)
                {
                    Type candidate = types[t];
                    if (candidate == null)
                    {
                        continue;
                    }

                    if (candidate.FullName == fullName || (!hasNamespace && candidate.Name == fullName))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }

        public static Component FindComponentByTypeName(string typeFullName, bool includeInactive = true)
        {
            Type type = FindType(typeFullName);
            if (type == null || !typeof(Component).IsAssignableFrom(type))
            {
                return null;
            }

            UnityEngine.Object[] found = UnityEngine.Object.FindObjectsByType(
                type,
                includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] is Component comp)
                {
                    return comp;
                }
            }

            return null;
        }

        public static List<Component> FindComponentsByTypeName(string typeFullName, bool includeInactive = true)
        {
            var result = new List<Component>();
            Type type = FindType(typeFullName);
            if (type == null || !typeof(Component).IsAssignableFrom(type))
            {
                return result;
            }

            UnityEngine.Object[] found = UnityEngine.Object.FindObjectsByType(
                type,
                includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] is Component comp)
                {
                    result.Add(comp);
                }
            }

            return result;
        }

        public static object InvokeMethod(object target, string methodName, params object[] args)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target), $"Cannot invoke '{methodName}' on null target.");
            }

            MethodInfo method = ResolveMethod(target.GetType(), methodName, false, args, out object[] preparedArgs);
            if (method == null)
            {
                throw new MissingMethodException(target.GetType().FullName, methodName);
            }

            try
            {
                return method.Invoke(target, preparedArgs);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        public static object InvokeStaticMethod(string typeFullName, string methodName, params object[] args)
        {
            Type type = FindType(typeFullName);
            if (type == null)
            {
                throw new TypeLoadException($"Type not found: {typeFullName}");
            }
            return InvokeStaticMethod(type, methodName, args);
        }

        public static object InvokeStaticMethod(Type type, string methodName, params object[] args)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type), $"Cannot invoke static '{methodName}' on null type.");
            }

            MethodInfo method = ResolveMethod(type, methodName, true, args, out object[] preparedArgs);
            if (method == null)
            {
                throw new MissingMethodException(type.FullName, methodName);
            }

            try
            {
                return method.Invoke(null, preparedArgs);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        public static object GetMemberValue(object target, string memberName)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target), $"Cannot read '{memberName}' from null target.");
            }

            return GetMemberValueInternal(target.GetType(), target, memberName, false);
        }

        public static object GetStaticMemberValue(string typeFullName, string memberName)
        {
            Type type = FindType(typeFullName);
            if (type == null)
            {
                throw new TypeLoadException($"Type not found: {typeFullName}");
            }
            return GetStaticMemberValue(type, memberName);
        }

        public static object GetStaticMemberValue(Type type, string memberName)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type), $"Cannot read static '{memberName}' from null type.");
            }

            return GetMemberValueInternal(type, null, memberName, true);
        }

        public static bool TryGetMemberValue(object target, string memberName, out object value)
        {
            value = null;
            if (target == null || string.IsNullOrEmpty(memberName))
            {
                return false;
            }

            Type current = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            while (current != null)
            {
                PropertyInfo prop = current.GetProperty(memberName, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.CanRead)
                {
                    value = prop.GetValue(target, null);
                    return true;
                }

                FieldInfo field = current.GetField(memberName, flags);
                if (field != null)
                {
                    value = field.GetValue(target);
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        public static void SetMemberValue(object target, string memberName, object value)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target), $"Cannot set '{memberName}' on null target.");
            }

            SetMemberValueInternal(target.GetType(), target, memberName, value, false);
        }

        public static void SetStaticMemberValue(string typeFullName, string memberName, object value)
        {
            Type type = FindType(typeFullName);
            if (type == null)
            {
                throw new TypeLoadException($"Type not found: {typeFullName}");
            }
            SetStaticMemberValue(type, memberName, value);
        }

        public static void SetStaticMemberValue(Type type, string memberName, object value)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type), $"Cannot set static '{memberName}' on null type.");
            }

            SetMemberValueInternal(type, null, memberName, value, true);
        }

        private static object GetMemberValueInternal(Type type, object instance, string memberName, bool isStatic)
        {
            BindingFlags flags = (isStatic ? BindingFlags.Static : BindingFlags.Instance)
                               | BindingFlags.Public
                               | BindingFlags.NonPublic
                               | BindingFlags.DeclaredOnly;

            Type current = type;
            while (current != null)
            {
                PropertyInfo prop = current.GetProperty(memberName, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.CanRead)
                {
                    return prop.GetValue(instance, null);
                }

                FieldInfo field = current.GetField(memberName, flags);
                if (field != null)
                {
                    return field.GetValue(instance);
                }

                current = current.BaseType;
            }

            throw new MissingMemberException(type.FullName, memberName);
        }

        private static void SetMemberValueInternal(Type type, object instance, string memberName, object value, bool isStatic)
        {
            BindingFlags flags = (isStatic ? BindingFlags.Static : BindingFlags.Instance)
                               | BindingFlags.Public
                               | BindingFlags.NonPublic
                               | BindingFlags.DeclaredOnly;

            Type current = type;
            while (current != null)
            {
                PropertyInfo prop = current.GetProperty(memberName, flags);
                if (prop != null && prop.GetIndexParameters().Length == 0 && prop.CanWrite)
                {
                    prop.SetValue(instance, ConvertIfNeeded(value, prop.PropertyType), null);
                    return;
                }

                FieldInfo field = current.GetField(memberName, flags);
                if (field != null)
                {
                    field.SetValue(instance, ConvertIfNeeded(value, field.FieldType));
                    return;
                }

                current = current.BaseType;
            }

            throw new MissingMemberException(type.FullName, memberName);
        }

        private static object ConvertIfNeeded(object value, Type targetType)
        {
            if (value == null || targetType.IsInstanceOfType(value))
            {
                return value;
            }

            Type nonNullType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (nonNullType.IsEnum)
            {
                if (value is string enumStr)
                {
                    return Enum.Parse(nonNullType, enumStr, true);
                }
                return Enum.ToObject(nonNullType, value);
            }

            if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(nonNullType))
            {
                return Convert.ChangeType(value, nonNullType);
            }

            return value;
        }

        private static MethodInfo ResolveMethod(Type type, string methodName, bool isStatic, object[] args, out object[] preparedArgs)
        {
            args ??= Array.Empty<object>();
            preparedArgs = args;

            BindingFlags flags = (isStatic ? BindingFlags.Static : BindingFlags.Instance)
                               | BindingFlags.Public
                               | BindingFlags.NonPublic
                               | BindingFlags.DeclaredOnly;

            MethodInfo best = null;
            int bestScore = -1;
            object[] bestArgs = args;

            Type current = type;
            while (current != null)
            {
                MethodInfo[] methods = current.GetMethods(flags);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != methodName)
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = m.GetParameters();
                    if (TryBindArguments(parameters, args, out object[] candidateArgs, out int score))
                    {
                        if (score > bestScore)
                        {
                            best = m;
                            bestScore = score;
                            bestArgs = candidateArgs;
                        }
                    }
                }

                if (best != null)
                {
                    preparedArgs = bestArgs;
                    return best;
                }

                current = current.BaseType;
            }

            return null;
        }

        private static bool TryBindArguments(ParameterInfo[] parameters, object[] args, out object[] boundArgs, out int score)
        {
            boundArgs = null;
            score = 0;

            if (args.Length > parameters.Length)
            {
                return false;
            }

            var candidate = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                ParameterInfo p = parameters[i];
                if (i < args.Length)
                {
                    object arg = args[i];
                    if (arg == null)
                    {
                        if (p.ParameterType.IsValueType && Nullable.GetUnderlyingType(p.ParameterType) == null)
                        {
                            return false;
                        }
                        candidate[i] = null;
                        score += 1;
                    }
                    else if (arg.GetType() == p.ParameterType)
                    {
                        candidate[i] = arg;
                        score += 3;
                    }
                    else if (p.ParameterType.IsInstanceOfType(arg))
                    {
                        candidate[i] = arg;
                        score += 2;
                    }
                    else
                    {
                        return false;
                    }
                }
                else if (p.IsOptional)
                {
                    candidate[i] = p.DefaultValue == DBNull.Value ? null : p.DefaultValue;
                }
                else
                {
                    return false;
                }
            }

            boundArgs = candidate;
            return true;
        }

        public static IEnumerator AwaitTask(object task, float timeoutSeconds, Action<object> onResult = null, Action<Exception> onError = null)
        {
            if (task == null)
            {
                onResult?.Invoke(null);
                yield break;
            }

            Type taskType = task.GetType();
            PropertyInfo isCompletedProp = taskType.GetProperty("IsCompleted", BindingFlags.Instance | BindingFlags.Public);
            if (isCompletedProp == null)
            {
                onResult?.Invoke(task);
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, timeoutSeconds);
            while (!(bool)isCompletedProp.GetValue(task, null))
            {
                if (Time.realtimeSinceStartup >= deadline)
                {
                    var timeoutEx = new TimeoutException($"Task of type '{taskType.FullName}' timed out after {timeoutSeconds:F1}s.");
                    if (onError != null)
                    {
                        onError(timeoutEx);
                        yield break;
                    }
                    throw timeoutEx;
                }
                yield return null;
            }

            PropertyInfo isFaultedProp = taskType.GetProperty("IsFaulted", BindingFlags.Instance | BindingFlags.Public);
            if (isFaultedProp != null && (bool)isFaultedProp.GetValue(task, null))
            {
                PropertyInfo exceptionProp = taskType.GetProperty("Exception", BindingFlags.Instance | BindingFlags.Public);
                Exception ex = exceptionProp?.GetValue(task, null) as Exception ?? new Exception($"Task '{taskType.FullName}' faulted.");
                if (ex is AggregateException agg && agg.InnerExceptions.Count == 1)
                {
                    ex = agg.InnerExceptions[0];
                }

                if (onError != null)
                {
                    onError(ex);
                    yield break;
                }
                throw ex;
            }

            PropertyInfo isCanceledProp = taskType.GetProperty("IsCanceled", BindingFlags.Instance | BindingFlags.Public);
            if (isCanceledProp != null && (bool)isCanceledProp.GetValue(task, null))
            {
                var cancelEx = new OperationCanceledException($"Task '{taskType.FullName}' was canceled.");
                if (onError != null)
                {
                    onError(cancelEx);
                    yield break;
                }
                throw cancelEx;
            }

            object result = null;
            PropertyInfo resultProp = taskType.GetProperty("Result", BindingFlags.Instance | BindingFlags.Public);
            if (resultProp != null && resultProp.PropertyType.Name != "VoidTaskResult")
            {
                result = resultProp.GetValue(task, null);
            }

            onResult?.Invoke(result);
        }

        public static IEnumerator WaitUntilOrTimeout(Func<bool> predicate, float timeoutSeconds, string description, Action<bool> onComplete = null)
        {
            float deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, timeoutSeconds);
            while (Time.realtimeSinceStartup < deadline)
            {
                if (predicate())
                {
                    onComplete?.Invoke(true);
                    yield break;
                }
                yield return null;
            }

            bool finalCheck = predicate();
            if (onComplete != null)
            {
                onComplete(finalCheck);
                yield break;
            }

            if (!finalCheck)
            {
                throw new TimeoutException($"Timed out after {timeoutSeconds:F1}s waiting for: {description}");
            }
        }

        public static IEnumerator WaitSecondsRealtime(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + Mathf.Max(0f, seconds);
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        #endregion

        #region Capture & Material Audit

        public static string ResolveProjectRelativePath(string relativeOutputPath)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.GetFullPath(Path.Combine(projectRoot, relativeOutputPath));
        }

        public static IEnumerator WaitForLoadingFadeOut(
            float timeoutSeconds = 15f,
            bool requireIsGameLoaded = true,
            Action<bool> onComplete = null)
        {
            Type commonType = FindType("Common");
            string lastBlocker = string.Empty;
            bool finished = false;

            yield return WaitUntilOrTimeout(
                () =>
                {
                    if (requireIsGameLoaded && commonType != null)
                    {
                        try
                        {
                            object cfg = GetStaticMemberValue(commonType, "gameConfig");
                            if (cfg != null && TryGetMemberValue(cfg, "isGameLoaded", out object loadedObj) && loadedObj is bool loaded && !loaded)
                            {
                                lastBlocker = "Common.gameConfig.isGameLoaded == false";
                                return false;
                            }
                        }
                        catch
                        {
                            // Ignore if gameConfig is not yet initialized.
                        }
                    }

                    List<Component> loaders = FindComponentsByTypeName("GameLoading", includeInactive: false);
                    for (int i = 0; i < loaders.Count; i++)
                    {
                        Component loader = loaders[i];
                        if (loader == null || !loader.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        if (TryGetMemberValue(loader, "spriteRenderer", out object srObj) && srObj is SpriteRenderer sr && sr != null && sr.gameObject.activeInHierarchy)
                        {
                            if (sr.color.a >= 0.05f)
                            {
                                lastBlocker = $"GameLoading '{GetHierarchyPath(loader.transform)}' spriteRenderer alpha={sr.color.a:F2}";
                                return false;
                            }
                        }
                        else
                        {
                            lastBlocker = $"GameLoading '{GetHierarchyPath(loader.transform)}' still active";
                            return false;
                        }
                    }

                    List<Component> loadCtrls = FindComponentsByTypeName("GameLoadingController", includeInactive: false);
                    for (int i = 0; i < loadCtrls.Count; i++)
                    {
                        Component ctrl = loadCtrls[i];
                        if (ctrl == null || !ctrl.gameObject.activeInHierarchy)
                        {
                            continue;
                        }

                        if (TryGetMemberValue(ctrl, "gameLoading", out object glObj) && glObj is Component glComp && glComp != null && glComp.gameObject.activeInHierarchy)
                        {
                            lastBlocker = $"GameLoadingController.gameLoading '{GetHierarchyPath(glComp.transform)}' still active";
                            return false;
                        }

                        if (TryGetMemberValue(ctrl, "blackBG", out object bgObj) && bgObj is Component bgComp && bgComp != null && bgComp.gameObject.activeInHierarchy)
                        {
                            Graphic graphic = bgComp.GetComponent<Graphic>();
                            if (graphic != null && graphic.enabled && graphic.color.a >= 0.05f)
                            {
                                lastBlocker = $"GameLoadingController.blackBG '{GetHierarchyPath(bgComp.transform)}' alpha={graphic.color.a:F2}";
                                return false;
                            }
                        }
                    }

                    // Catch orphaned loading curtains (e.g., if GameLoading component was destroyed without destroying its GameObject).
                    SpriteRenderer[] allSprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    for (int i = 0; i < allSprites.Length; i++)
                    {
                        SpriteRenderer sr = allSprites[i];
                        if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.color.a < 0.05f)
                        {
                            continue;
                        }

                        string spriteName = sr.sprite != null ? sr.sprite.name : string.Empty;
                        string path = GetHierarchyPath(sr.transform);
                        if (spriteName.IndexOf("loading_bg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            path.IndexOf("GameLoading", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            lastBlocker = $"Active loading SpriteRenderer '{path}' sprite='{spriteName}' alpha={sr.color.a:F2}";
                            return false;
                        }
                    }

                    Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    for (int i = 0; i < canvases.Length; i++)
                    {
                        Canvas c = canvases[i];
                        if (c == null || !c.gameObject.activeInHierarchy ||
                            c.name.IndexOf("GameLoadingCanvas", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        Graphic[] graphics = c.GetComponentsInChildren<Graphic>(false);
                        for (int g = 0; g < graphics.Length; g++)
                        {
                            Graphic gr = graphics[g];
                            if (gr != null && gr.enabled && gr.gameObject.activeInHierarchy && gr.color.a >= 0.05f)
                            {
                                lastBlocker = $"Active GameLoadingCanvas Graphic '{GetHierarchyPath(gr.transform)}' alpha={gr.color.a:F2}";
                                return false;
                            }
                        }
                    }

                    return true;
                },
                timeoutSeconds,
                "GameLoading fade-out to complete",
                done =>
                {
                    finished = done;
                    if (!done)
                    {
                        Debug.LogWarning($"[PlayModeTestHarness] WaitForLoadingFadeOut timed out after {timeoutSeconds:F1}s (lastBlocker: {lastBlocker}).");
                        DumpActiveSceneDiagnostics("WaitForLoadingFadeOut timeout");
                    }
                });

            onComplete?.Invoke(finished);
        }

        public static void DumpActiveSceneDiagnostics(string context)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[PlayModeTestHarness] Diagnostics ({context}) — activeScene='{SceneManager.GetActiveScene().name}', loadedScenes={SceneManager.sceneCount}:");

            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene sc = SceneManager.GetSceneAt(s);
                GameObject[] roots = sc.GetRootGameObjects();
                var activeRootNames = new List<string>();
                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] != null && roots[r].activeInHierarchy)
                    {
                        activeRootNames.Add(roots[r].name);
                    }
                }
                sb.AppendLine($"  Scene '{sc.name}' activeRoots ({activeRootNames.Count}): [{string.Join(", ", activeRootNames)}]");
            }

            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            sb.AppendLine($"  Active Canvases ({canvases.Length}):");
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null) continue;
                sb.AppendLine($"    - '{GetHierarchyPath(c.transform)}' mode={c.renderMode} layer='{c.sortingLayerName}' order={c.sortingOrder} activeChildren={CountActiveDirectChildren(c.transform)}");
            }

            SpriteRenderer[] sprites = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var loadingSprites = new List<string>();
            for (int i = 0; i < sprites.Length; i++)
            {
                SpriteRenderer sr = sprites[i];
                if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.color.a < 0.05f) continue;
                string sn = sr.sprite != null ? sr.sprite.name : string.Empty;
                string p = GetHierarchyPath(sr.transform);
                if (sn.IndexOf("loading", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    p.IndexOf("loading", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    loadingSprites.Add($"{p} (sprite='{sn}', alpha={sr.color.a:F2})");
                }
            }
            if (loadingSprites.Count > 0)
            {
                sb.AppendLine($"  Active Loading SpriteRenderers ({loadingSprites.Count}): [{string.Join("; ", loadingSprites)}]");
            }

            Debug.LogWarning(sb.ToString());
        }

        private static int CountActiveDirectChildren(Transform t)
        {
            int count = 0;
            for (int i = 0; i < t.childCount; i++)
            {
                if (t.GetChild(i).gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        private sealed class CameraRestoreState
        {
            public Camera Camera;
            public RenderTexture TargetTexture;
            public CameraClearFlags ClearFlags;
            public Color BackgroundColor;
            public Component UrpData;
            public object RenderType;
        }

        private sealed class StackAddition
        {
            public IList Stack;
            public Camera OverlayCamera;
        }

        private sealed class StackRemoval
        {
            public IList Stack;
            public int Index;
            public Camera OverlayCamera;
        }

        public static CaptureStats CaptureActiveScenePng(string relativeOutputPath, int width = DefaultCaptureWidth, int height = DefaultCaptureHeight)
        {
            var stats = new CaptureStats
            {
                width = width,
                height = height,
                outputPath = relativeOutputPath,
                cameraName = string.Empty,
                error = string.Empty
            };

            GameObject tempCameraGo = null;
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = null;
            RenderTexture overlayRt = null;
            Texture2D tex = null;
            Texture2D overlayTex = null;
            var canvasSnapshots = new List<CanvasSnapshot>();
            var cameraRestores = new List<CameraRestoreState>();
            var stackAdditions = new List<StackAddition>();
            var stackRemovals = new List<StackRemoval>();
            var camLog = new StringBuilder();
            var canvasLog = new StringBuilder();

            try
            {
                List<Camera> baseCameras = CollectSortedBaseCameras(out List<Camera> unstackedOverlays, out Dictionary<Camera, string> camTypeLabels, out Dictionary<Camera, IList> camStacks, out tempCameraGo);
                if (baseCameras.Count == 0)
                {
                    stats.error = "camera_unavailable";
                    return stats;
                }

                Camera topBaseCamera = baseCameras[baseCameras.Count - 1];
                stats.cameraName = string.Join(" + ", baseCameras.Select(c => c.name));

                // Temporarily attach unstacked URP Overlay cameras to the topmost Base camera stack.
                if (unstackedOverlays.Count > 0 && camStacks.TryGetValue(topBaseCamera, out IList topStack) && topStack != null)
                {
                    for (int i = 0; i < unstackedOverlays.Count; i++)
                    {
                        Camera overlay = unstackedOverlays[i];
                        if (!topStack.Contains(overlay))
                        {
                            topStack.Add(overlay);
                            stackAdditions.Add(new StackAddition { Stack = topStack, OverlayCamera = overlay });
                        }
                    }
                }

                float defaultPlaneDistance = ResolveCanvasPlaneDistance(topBaseCamera);
                float minExistingPlaneDistance = defaultPlaneDistance;
                var overlayCanvasesToSwitch = new List<Canvas>();
                var overlayCamCanvasTargets = new HashSet<Camera>();

                Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < canvases.Length; i++)
                {
                    Canvas canvas = canvases[i];
                    if (canvas == null)
                    {
                        continue;
                    }

                    stats.canvasCount++;
                    if (!canvas.isRootCanvas || !canvas.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        overlayCanvasesToSwitch.Add(canvas);
                    }
                    else if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != null)
                    {
                        if (canvas.worldCamera == topBaseCamera)
                        {
                            minExistingPlaneDistance = Mathf.Min(minExistingPlaneDistance, canvas.planeDistance);
                        }
                        else if (!baseCameras.Contains(canvas.worldCamera) &&
                                 canvas.name.IndexOf("ModalSpawner", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                 CountActiveDirectChildren(canvas.transform) > 0)
                        {
                            overlayCamCanvasTargets.Add(canvas.worldCamera);
                        }

                        canvasLog.Append($"[SSC:{canvas.name} cam='{canvas.worldCamera.name}' layer='{canvas.sortingLayerName}' order={canvas.sortingOrder} plane={canvas.planeDistance:F1}] ");
                    }
                }

                // Promote stacked URP Overlay cameras that host active ScreenSpaceCamera canvases (e.g., ModalViewingCamera -> ModalSpawner)
                // into standalone Base passes rendered after topBaseCamera so Unity 6 URP renders both SpriteRenderers and UI Canvas Graphics.
                Type urpCamDataType = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
                Type urpRenderTypeEnum = FindType("UnityEngine.Rendering.Universal.CameraRenderType");
                if (overlayCamCanvasTargets.Count > 0 && urpCamDataType != null && urpRenderTypeEnum != null)
                {
                    object baseRenderTypeVal = Enum.Parse(urpRenderTypeEnum, "Base");
                    foreach (Camera baseCam in baseCameras.ToList())
                    {
                        if (!camStacks.TryGetValue(baseCam, out IList stack) || stack == null)
                        {
                            continue;
                        }

                        for (int s = stack.Count - 1; s >= 0; s--)
                        {
                            if (!(stack[s] is Camera stackedCam) || stackedCam == null || !overlayCamCanvasTargets.Contains(stackedCam))
                            {
                                continue;
                            }

                            Component overlayData = stackedCam.GetComponent(urpCamDataType);
                            if (overlayData == null || !TryGetMemberValue(overlayData, "renderType", out object origRenderType))
                            {
                                continue;
                            }

                            stackRemovals.Add(new StackRemoval { Stack = stack, Index = s, OverlayCamera = stackedCam });
                            stack.RemoveAt(s);

                            cameraRestores.Add(new CameraRestoreState
                            {
                                Camera = stackedCam,
                                TargetTexture = stackedCam.targetTexture,
                                ClearFlags = stackedCam.clearFlags,
                                BackgroundColor = stackedCam.backgroundColor,
                                UrpData = overlayData,
                                RenderType = origRenderType
                            });

                            SetMemberValue(overlayData, "renderType", baseRenderTypeVal);
                            camTypeLabels[stackedCam] = "PromotedOverlay";
                            baseCameras.Add(stackedCam);
                        }
                    }
                }

                // Sort ScreenSpaceOverlay canvases ascending by (sortingLayerValue, sortingOrder) and place them strictly in front of existing canvases.
                overlayCanvasesToSwitch.Sort((a, b) =>
                {
                    int layerCmp = SortingLayer.GetLayerValueFromID(a.sortingLayerID).CompareTo(SortingLayer.GetLayerValueFromID(b.sortingLayerID));
                    if (layerCmp != 0) return layerCmp;
                    return a.sortingOrder.CompareTo(b.sortingOrder);
                });

                float minClip = Mathf.Max(0.01f, topBaseCamera.nearClipPlane + 0.1f);
                float maxClip = Mathf.Max(minClip, topBaseCamera.farClipPlane - 0.1f);
                float frontPlaneStart = Mathf.Clamp(minExistingPlaneDistance - 1f, minClip, maxClip);

                for (int i = 0; i < overlayCanvasesToSwitch.Count; i++)
                {
                    Canvas canvas = overlayCanvasesToSwitch[i];
                    canvasSnapshots.Add(new CanvasSnapshot
                    {
                        Canvas = canvas,
                        RenderMode = canvas.renderMode,
                        WorldCamera = canvas.worldCamera,
                        PlaneDistance = canvas.planeDistance,
                        SortingLayerID = canvas.sortingLayerID,
                        SortingOrder = canvas.sortingOrder
                    });

                    float assignedPlane = Mathf.Clamp(frontPlaneStart - (i * 0.5f), minClip, maxClip);
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = topBaseCamera;
                    canvas.planeDistance = assignedPlane;
                    stats.overlayCanvasesSwitched++;

                    canvasLog.Append($"[SSO:{canvas.name} layer='{canvas.sortingLayerName}' order={canvas.sortingOrder} plane={assignedPlane:F1}] ");
                }

                Canvas.ForceUpdateCanvases();

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                rt.Create();

                // URP RenderGraph clears color on every Base camera regardless of clearFlags, so render i == 0 into rt
                // and each subsequent Base camera (including promoted overlays) into a transparent RT composited over rt.
                Color[] pixels = null;
                bool compositedOverlay = false;

                for (int i = 0; i < baseCameras.Count; i++)
                {
                    Camera cam = baseCameras[i];
                    if (cam == null)
                    {
                        continue;
                    }

                    bool alreadyRecorded = cameraRestores.Any(r => r.Camera == cam);
                    if (!alreadyRecorded)
                    {
                        cameraRestores.Add(new CameraRestoreState
                        {
                            Camera = cam,
                            TargetTexture = cam.targetTexture,
                            ClearFlags = cam.clearFlags,
                            BackgroundColor = cam.backgroundColor
                        });
                    }

                    string urpLabel = camTypeLabels.TryGetValue(cam, out string lbl) ? lbl : "NonURP";
                    int stackCount = camStacks.TryGetValue(cam, out IList st) && st != null ? st.Count : 0;
                    camLog.Append($"[{cam.name} depth={cam.depth} clear={cam.clearFlags} mask=0x{cam.cullingMask:X} type={urpLabel} stack={stackCount}] ");

                    if (pixels == null)
                    {
                        cam.targetTexture = rt;
                        cam.Render();

                        RenderTexture.active = rt;
                        tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                        tex.Apply(false, false);
                        pixels = tex.GetPixels();
                    }
                    else
                    {
                        if (overlayRt == null)
                        {
                            overlayRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                            overlayRt.Create();
                        }
                        if (overlayTex == null)
                        {
                            overlayTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                        }

                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                        cam.targetTexture = overlayRt;
                        cam.Render();

                        RenderTexture.active = overlayRt;
                        overlayTex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                        overlayTex.Apply(false, false);
                        Color[] overlayPixels = overlayTex.GetPixels();
                        for (int p = 0; p < pixels.Length && p < overlayPixels.Length; p++)
                        {
                            Color ov = overlayPixels[p];
                            float a = ov.a;
                            if (a <= 0f) continue;
                            Color dst = pixels[p];
                            float invA = 1f - a;
                            pixels[p] = new Color(
                                Mathf.Clamp01(ov.r + dst.r * invA),
                                Mathf.Clamp01(ov.g + dst.g * invA),
                                Mathf.Clamp01(ov.b + dst.b * invA),
                                1f);
                        }
                        compositedOverlay = true;
                    }
                }

                if (tex == null)
                {
                    RenderTexture.active = rt;
                    tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                    tex.Apply(false, false);
                    pixels = tex.GetPixels();
                }
                else if (compositedOverlay)
                {
                    tex.SetPixels(pixels);
                    tex.Apply(false, false);
                }

                Debug.Log($"[PlayModeTestHarness] Capture '{relativeOutputPath}' screen={Screen.width}x{Screen.height} cameras={camLog}canvases={canvasLog}");

                int totalPixels = pixels.Length;
                int pinkPixels = 0;
                int nonBlackPixels = 0;
                for (int i = 0; i < totalPixels; i++)
                {
                    Color p = pixels[i];
                    if (p.r > 0.9f && p.g < 0.1f && p.b > 0.9f)
                    {
                        pinkPixels++;
                    }
                    if (p.r > 0.02f || p.g > 0.02f || p.b > 0.02f)
                    {
                        nonBlackPixels++;
                    }
                }

                stats.pinkPixelCount = pinkPixels;
                stats.pinkPixelRatio = totalPixels > 0 ? (float)pinkPixels / totalPixels : 0f;
                stats.nonBlackRatio = totalPixels > 0 ? (float)nonBlackPixels / totalPixels : 0f;

                var distinct = new HashSet<int>();
                int stride = Math.Max(1, totalPixels / 2048);
                for (int i = 0; i < totalPixels; i += stride)
                {
                    Color p = pixels[i];
                    int r5 = Mathf.Clamp(Mathf.RoundToInt(p.r * 31f), 0, 31);
                    int g5 = Mathf.Clamp(Mathf.RoundToInt(p.g * 31f), 0, 31);
                    int b5 = Mathf.Clamp(Mathf.RoundToInt(p.b * 31f), 0, 31);
                    distinct.Add((r5 << 10) | (g5 << 5) | b5);
                }
                stats.sampledDistinctColors = distinct.Count;
                stats.isSolidColor = distinct.Count <= 2;

                string fullPngPath = ResolveProjectRelativePath(relativeOutputPath);
                string pngDir = Path.GetDirectoryName(fullPngPath);
                if (!string.IsNullOrEmpty(pngDir) && !Directory.Exists(pngDir))
                {
                    Directory.CreateDirectory(pngDir);
                }

                File.WriteAllBytes(fullPngPath, tex.EncodeToPNG());
                stats.success = true;
            }
            catch (Exception ex)
            {
                stats.error = ex.Message;
                Debug.LogError($"[PlayModeTestHarness] Capture failed for '{relativeOutputPath}': {ex}");
            }
            finally
            {
                for (int i = cameraRestores.Count - 1; i >= 0; i--)
                {
                    CameraRestoreState restore = cameraRestores[i];
                    if (restore.Camera != null)
                    {
                        restore.Camera.targetTexture = restore.TargetTexture;
                        restore.Camera.clearFlags = restore.ClearFlags;
                        restore.Camera.backgroundColor = restore.BackgroundColor;
                    }
                    if (restore.UrpData != null && restore.RenderType != null)
                    {
                        try
                        {
                            SetMemberValue(restore.UrpData, "renderType", restore.RenderType);
                        }
                        catch
                        {
                            // Best-effort restore of URP camera renderType.
                        }
                    }
                }

                for (int i = stackRemovals.Count - 1; i >= 0; i--)
                {
                    StackRemoval removed = stackRemovals[i];
                    if (removed.Stack != null && removed.OverlayCamera != null && !removed.Stack.Contains(removed.OverlayCamera))
                    {
                        int insertIdx = Mathf.Clamp(removed.Index, 0, removed.Stack.Count);
                        removed.Stack.Insert(insertIdx, removed.OverlayCamera);
                    }
                }

                for (int i = stackAdditions.Count - 1; i >= 0; i--)
                {
                    StackAddition added = stackAdditions[i];
                    if (added.Stack != null && added.OverlayCamera != null)
                    {
                        added.Stack.Remove(added.OverlayCamera);
                    }
                }

                RenderTexture.active = prevActive;

                for (int i = 0; i < canvasSnapshots.Count; i++)
                {
                    CanvasSnapshot snap = canvasSnapshots[i];
                    if (snap.Canvas != null)
                    {
                        snap.Canvas.renderMode = snap.RenderMode;
                        snap.Canvas.worldCamera = snap.WorldCamera;
                        snap.Canvas.planeDistance = snap.PlaneDistance;
                        snap.Canvas.sortingLayerID = snap.SortingLayerID;
                        snap.Canvas.sortingOrder = snap.SortingOrder;
                    }
                }

                if (canvasSnapshots.Count > 0)
                {
                    Canvas.ForceUpdateCanvases();
                }

                if (overlayTex != null)
                {
                    UnityEngine.Object.DestroyImmediate(overlayTex);
                }

                if (tex != null)
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }

                if (overlayRt != null)
                {
                    overlayRt.Release();
                    UnityEngine.Object.DestroyImmediate(overlayRt);
                }

                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }

                if (tempCameraGo != null)
                {
                    UnityEngine.Object.DestroyImmediate(tempCameraGo);
                }
            }

            return stats;
        }

        private static float ResolveCanvasPlaneDistance(Camera targetCam)
        {
            float preferred = 100f;
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c != null && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera == targetCam)
                {
                    preferred = Mathf.Max(preferred, c.planeDistance);
                }
            }

            return Mathf.Clamp(
                preferred,
                Mathf.Max(0.01f, targetCam.nearClipPlane + 0.1f),
                Mathf.Max(0.1f, targetCam.farClipPlane - 0.1f));
        }

        private static List<Camera> CollectSortedBaseCameras(
            out List<Camera> unstackedOverlays,
            out Dictionary<Camera, string> camTypeLabels,
            out Dictionary<Camera, IList> camStacks,
            out GameObject tempCameraGo)
        {
            unstackedOverlays = new List<Camera>();
            camTypeLabels = new Dictionary<Camera, string>();
            camStacks = new Dictionary<Camera, IList>();
            tempCameraGo = null;

            Type urpCamDataType = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            var stackedOverlays = new HashSet<Camera>();
            var baseCameras = new List<Camera>();
            var overlayCameras = new List<Camera>();

            Camera[] allCameras = Camera.allCameras;
            for (int i = 0; i < allCameras.Length; i++)
            {
                Camera cam = allCameras[i];
                if (cam == null || !cam.enabled || !cam.gameObject.activeInHierarchy || cam.targetTexture != null)
                {
                    continue;
                }

                if (urpCamDataType != null)
                {
                    Component data = cam.GetComponent(urpCamDataType);
                    if (data != null)
                    {
                        bool isOverlay = false;
                        if (TryGetMemberValue(data, "renderType", out object renderTypeObj) && renderTypeObj != null)
                        {
                            string rtName = renderTypeObj.ToString();
                            camTypeLabels[cam] = rtName;
                            isOverlay = string.Equals(rtName, "Overlay", StringComparison.OrdinalIgnoreCase);
                        }

                        if (!isOverlay)
                        {
                            if (TryGetMemberValue(data, "cameraStack", out object stackObj) && stackObj is IList stackList)
                            {
                                camStacks[cam] = stackList;
                                for (int s = 0; s < stackList.Count; s++)
                                {
                                    if (stackList[s] is Camera stacked && stacked != null)
                                    {
                                        stackedOverlays.Add(stacked);
                                    }
                                }
                            }
                            baseCameras.Add(cam);
                        }
                        else
                        {
                            overlayCameras.Add(cam);
                        }
                        continue;
                    }
                }

                camTypeLabels[cam] = "Legacy";
                baseCameras.Add(cam);
            }

            baseCameras.Sort((a, b) => a.depth.CompareTo(b.depth));
            overlayCameras.Sort((a, b) => a.depth.CompareTo(b.depth));

            for (int i = 0; i < overlayCameras.Count; i++)
            {
                Camera overlay = overlayCameras[i];
                if (!stackedOverlays.Contains(overlay))
                {
                    unstackedOverlays.Add(overlay);
                }
            }

            if (baseCameras.Count == 0)
            {
                tempCameraGo = new GameObject("TempPlayModeCaptureCamera");
                Camera fallback = tempCameraGo.AddComponent<Camera>();
                fallback.clearFlags = CameraClearFlags.SolidColor;
                fallback.backgroundColor = Color.black;
                fallback.orthographic = true;
                fallback.orthographicSize = 5f;
                fallback.nearClipPlane = 0.3f;
                fallback.farClipPlane = 1000f;
                tempCameraGo.transform.position = new Vector3(0f, 0f, -10f);
                camTypeLabels[fallback] = "Fallback";
                baseCameras.Add(fallback);
            }

            return baseCameras;
        }

        public static int CountPinkMaterialsInLoadedScenes()
        {
            return CountPinkMaterialsInLoadedScenes(out _);
        }

        public static int CountPinkMaterialsInLoadedScenes(out List<string> diagnostics)
        {
            diagnostics = new List<string>();

            int emptyMaterialRenderers = 0;
            Renderer[] activeRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < activeRenderers.Length; i++)
            {
                Renderer r = activeRenderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                string path = GetHierarchyPath(r.transform);
                string sceneName = r.gameObject.scene.IsValid() ? r.gameObject.scene.name : "DontDestroyOnLoad";

                if (mats == null || mats.Length == 0)
                {
                    // Empty material arrays (e.g., completed/cleared Spine SkeletonAnimation FX) render nothing and are not pink/broken shaders.
                    emptyMaterialRenderers++;
                    continue;
                }

                bool hasActiveTrails = false;
                if (r is ParticleSystemRenderer)
                {
                    ParticleSystem ps = r.GetComponent<ParticleSystem>();
                    hasActiveTrails = ps != null && ps.trails.enabled;
                }

                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null && r is ParticleSystemRenderer && m == 1 && !hasActiveTrails)
                    {
                        continue;
                    }

                    InspectMaterial(diagnostics, sceneName, $"{path} [mat:{m}]", r.GetType().Name, mat);
                }
            }

            Graphic[] activeGraphics = UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < activeGraphics.Length; i++)
            {
                Graphic g = activeGraphics[i];
                if (g == null || !g.enabled || !g.gameObject.activeInHierarchy)
                {
                    continue;
                }

                string path = GetHierarchyPath(g.transform);
                string sceneName = g.gameObject.scene.IsValid() ? g.gameObject.scene.name : "DontDestroyOnLoad";
                InspectMaterial(diagnostics, sceneName, path, g.GetType().Name, g.material);
            }

            if (emptyMaterialRenderers > 0)
            {
                Debug.Log($"[PlayModeTestHarness] Skipped {emptyMaterialRenderers} active renderer(s) with empty sharedMaterials array (not broken/pink shaders).");
            }

            return diagnostics.Count;
        }

        private static void InspectMaterial(List<string> diagnostics, string sceneName, string path, string componentType, Material mat)
        {
            if (mat == null)
            {
                diagnostics.Add($"{sceneName}:{path} ({componentType}) -> material_null");
                return;
            }

            Shader shader = mat.shader;
            if (shader == null)
            {
                diagnostics.Add($"{sceneName}:{path} ({componentType}, mat='{mat.name}') -> shader_null");
                return;
            }

            if (string.Equals(shader.name, ErrorShaderName, StringComparison.Ordinal))
            {
                diagnostics.Add($"{sceneName}:{path} ({componentType}, mat='{mat.name}') -> shader_error ({shader.name})");
                return;
            }

            if (!shader.isSupported)
            {
                diagnostics.Add($"{sceneName}:{path} ({componentType}, mat='{mat.name}') -> shader_unsupported ({shader.name})");
            }
        }

        public static string GetHierarchyPath(Transform t)
        {
            if (t == null)
            {
                return string.Empty;
            }

            var stack = new Stack<string>();
            Transform current = t;
            while (current != null)
            {
                stack.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", stack);
        }

        #endregion
    }
}
