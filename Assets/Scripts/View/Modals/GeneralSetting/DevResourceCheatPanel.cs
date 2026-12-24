using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Runtime offline Dev Resource Cheat panel (toggle with F9 or Settings -> DEV CHEAT (F9)).
/// Lazily constructs its overlay UI only on first open so startup has zero overhead.
/// </summary>
public class DevResourceCheatPanel : MonoBehaviour
{
    private static DevResourceCheatPanel _instance;

    private GameObject _rootCanvasGo;
    private TMP_FontAsset _font;
    private TextMeshProUGUI _statusText;
    private TMP_InputField _customIdInput;
    private TMP_InputField _customAmountInput;
    private bool _isBusy;

    private readonly List<Action<Dictionary<string, int>, int, int, int, int, int>> _rowRefreshes =
        new List<Action<Dictionary<string, int>, int, int, int, int, int>>();

    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.72f);
    private static readonly Color PanelBgColor = new Color(0.08f, 0.06f, 0.04f, 0.97f);
    private static readonly Color RowBgColor = new Color(0.14f, 0.11f, 0.07f, 0.92f);
    private static readonly Color HeaderBgColor = new Color(0.18f, 0.13f, 0.06f, 1f);
    private static readonly Color GoldColor = new Color(0.78f, 0.64f, 0.29f, 1f);
    private static readonly Color ButtonBgColor = new Color(0.32f, 0.24f, 0.10f, 1f);
    private static readonly Color ButtonAccentColor = new Color(0.55f, 0.40f, 0.12f, 1f);
    private static readonly Color CloseBgColor = new Color(0.48f, 0.14f, 0.12f, 1f);
    private static readonly Color TextPrimaryColor = new Color(0.96f, 0.93f, 0.85f, 1f);
    private static readonly Color TextMutedColor = new Color(0.80f, 0.73f, 0.56f, 1f);
    private static readonly Color TextSuccessColor = new Color(0.52f, 0.92f, 0.56f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private static DevResourceCheatPanel EnsureInstance()
    {
        if (_instance != null) return _instance;

        var existing = FindFirstObjectByType<DevResourceCheatPanel>();
        if (existing != null)
        {
            _instance = existing;
            return _instance;
        }

        var go = new GameObject("DevResourceCheatHost");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<DevResourceCheatPanel>();
        return _instance;
    }

    public static void Show(TMP_FontAsset preferredFont = null)
    {
        var inst = EnsureInstance();
        inst.ShowInternal(preferredFont);
    }

    public static void Hide()
    {
        if (_instance != null && _instance._rootCanvasGo != null)
        {
            _instance._rootCanvasGo.SetActive(false);
        }
    }

    public static void Toggle(TMP_FontAsset preferredFont = null)
    {
        var inst = EnsureInstance();
        if (inst._rootCanvasGo != null && inst._rootCanvasGo.activeSelf)
        {
            inst._rootCanvasGo.SetActive(false);
        }
        else
        {
            inst.ShowInternal(preferredFont);
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F9))
        {
            Toggle(_font);
        }
        else if (_rootCanvasGo != null && _rootCanvasGo.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            _rootCanvasGo.SetActive(false);
        }
    }

    private void ShowInternal(TMP_FontAsset preferredFont)
    {
        EnsureUiBuilt(preferredFont);
        EnsureEventSystemExists();
        _rootCanvasGo.SetActive(true);
        _rootCanvasGo.transform.SetAsLastSibling();
        RefreshLiveCounts();
        SetStatus("Nhấn F9 hoặc ESC để đóng. Thay đổi lưu ngay vào offline_state.json.", TextMutedColor);
    }

    private static void EnsureEventSystemExists()
    {
        if (EventSystem.current != null) return;
        var esGo = new GameObject("DevCheatEventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(esGo);
    }

    private TMP_FontAsset ResolveFont(TMP_FontAsset preferred)
    {
        if (preferred != null) return preferred;
        if (_font != null) return _font;
        if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;

        var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        if (loaded != null && loaded.Length > 0)
        {
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null) return loaded[i];
            }
        }
        return null;
    }

    private void EnsureUiBuilt(TMP_FontAsset preferredFont)
    {
        if (_rootCanvasGo != null)
        {
            if (preferredFont != null && _font == null) _font = preferredFont;
            return;
        }

        _font = ResolveFont(preferredFont);

        _rootCanvasGo = new GameObject("DevResourceCheatCanvas");
        _rootCanvasGo.transform.SetParent(transform, false);

        var canvas = _rootCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = _rootCanvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        _rootCanvasGo.AddComponent<GraphicRaycaster>();

        // Dark backdrop (click outside to close)
        var backdropGo = CreateUiObject("Backdrop", _rootCanvasGo.transform);
        StretchFull(backdropGo.GetComponent<RectTransform>());
        var backdropImg = backdropGo.AddComponent<Image>();
        backdropImg.color = BackdropColor;
        var backdropBtn = backdropGo.AddComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(Hide);

        // Main window frame
        var panelGo = CreateUiObject("Window", _rootCanvasGo.transform);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(1080f, 840f);
        var panelImg = panelGo.AddComponent<Image>();
        panelImg.color = PanelBgColor;
        AddOutline(panelGo, GoldColor, new Vector2(2f, -2f));

        // Header bar
        var headerGo = CreateUiObject("Header", panelGo.transform);
        var headerRt = headerGo.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 82f);
        var headerImg = headerGo.AddComponent<Image>();
        headerImg.color = HeaderBgColor;
        AddOutline(headerGo, GoldColor, new Vector2(0f, -1f));

        var titleText = CreateText("Title", headerGo.transform, "DEV CHEAT — TÀI NGUYÊN (F9)", 30, TextStyles(FontStyles.Bold), GoldColor, TextAlignmentOptions.Left);
        var titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(28f, 24f);
        titleRt.offsetMax = new Vector2(-100f, -4f);

        _statusText = CreateText("StatusText", headerGo.transform, "", 18, FontStyles.Normal, TextMutedColor, TextAlignmentOptions.Left);
        var statusRt = _statusText.rectTransform;
        statusRt.anchorMin = new Vector2(0f, 0f);
        statusRt.anchorMax = new Vector2(1f, 0f);
        statusRt.pivot = new Vector2(0.5f, 0f);
        statusRt.anchoredPosition = new Vector2(-36f, 6f);
        statusRt.sizeDelta = new Vector2(-128f, 26f);

        var closeBtn = CreateButton("CloseButton", headerGo.transform, "X", 26, CloseBgColor, () => Hide());
        var closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-18f, 0f);
        closeRt.sizeDelta = new Vector2(56f, 52f);

        // Full Pack banner button
        var fullPackBtn = CreateButton(
            "FullPackButton",
            panelGo.transform,
            "FULL PACK (Cộng nhanh tất cả tài nguyên + Trứng + Vé + XP)",
            23,
            ButtonAccentColor,
            () => _ = ApplyFullPackAsync());
        var fpRt = fullPackBtn.GetComponent<RectTransform>();
        fpRt.anchorMin = new Vector2(0f, 1f);
        fpRt.anchorMax = new Vector2(1f, 1f);
        fpRt.pivot = new Vector2(0.5f, 1f);
        fpRt.anchoredPosition = new Vector2(0f, -96f);
        fpRt.sizeDelta = new Vector2(-44f, 58f);

        // Scrollable rows container
        var scrollGo = CreateUiObject("ScrollArea", panelGo.transform);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0f, 0f);
        scrollRt.anchorMax = new Vector2(1f, 1f);
        scrollRt.offsetMin = new Vector2(22f, 92f);
        scrollRt.offsetMax = new Vector2(-22f, -168f);
        var scrollImg = scrollGo.AddComponent<Image>();
        scrollImg.color = new Color(0.05f, 0.04f, 0.03f, 0.7f);

        var scrollRect = scrollGo.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 36f;

        var viewportGo = CreateUiObject("Viewport", scrollGo.transform);
        StretchFull(viewportGo.GetComponent<RectTransform>());
        viewportGo.AddComponent<RectMask2D>();
        var vpImg = viewportGo.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);
        vpImg.raycastTarget = true;

        var contentGo = CreateUiObject("Content", viewportGo.transform);
        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);

        var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(10, 10, 10, 10);
        vlg.spacing = 8f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = contentGo.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportGo.GetComponent<RectTransform>();
        scrollRect.content = contentRt;

        BuildCheatRows(contentGo.transform);

        // Footer custom grant bar
        BuildFooterCustomBar(panelGo.transform);
    }

    private void BuildCheatRows(Transform content)
    {
        AddSingleResourceRow(content, "Gold (R-01)", "R-01",
            ("+10K", 10000), ("+100K", 100000), ("+1M", 1000000));
        AddSingleResourceRow(content, "Crystal (R-02)", "R-02",
            ("+1K", 1000), ("+10K", 10000), ("+100K", 100000));
        AddHeroXpRow(content);
        AddSingleResourceRow(content, "Battle Pass XP (R-41)", "R-41",
            ("+500", 500), ("+2K", 2000));
        AddSingleResourceRow(content, "Wood (R-03)", "R-03",
            ("+10K", 10000), ("+100K", 100000));
        AddSingleResourceRow(content, "Water (R-04)", "R-04",
            ("+10K", 10000), ("+100K", 100000));
        AddSingleResourceRow(content, "Coal (R-05)", "R-05",
            ("+10K", 10000), ("+100K", 100000));
        AddSingleResourceRow(content, "Stone (R-06)", "R-06",
            ("+10K", 10000), ("+100K", 100000));
        AddSingleResourceRow(content, "Smithing Iron (R-11)", "R-11",
            ("+1K", 1000), ("+10K", 10000));
        AddSingleResourceRow(content, "Blacksmith Hammer (R-30)", "R-30",
            ("+10", 10), ("+100", 100));
        AddGroupResourceRow(
            content,
            "Element Frames (R-16..R-19)",
            new[] { "R-16", "R-17", "R-18", "R-19" },
            ("+10 All", 10), ("+50 All", 50));
        AddSingleResourceRow(content, "Hero Egg (R-29)", "R-29",
            ("+5", 5), ("+20", 20));
        AddGroupResourceRow(
            content,
            "Element Eggs (R-35..R-38)",
            new[] { "R-35", "R-36", "R-37", "R-38" },
            ("+5 All", 5), ("+20 All", 20));
        AddSingleResourceRow(content, "Rune Ticket (R-31)", "R-31",
            ("+10", 10), ("+100", 100));
        AddGroupResourceRow(
            content,
            "Gear Blueprints (R-20..23 & BP|E-01..04)",
            new[] { "R-20", "R-21", "R-22", "R-23", "BP|E-01", "BP|E-02", "BP|E-03", "BP|E-04" },
            ("+10 All", 10), ("+50 All", 50));
        AddTicketsRow(content);
    }

    private void AddSingleResourceRow(Transform content, string label, string resourceId, params (string text, int amount)[] actions)
    {
        var rowLabel = CreateRowBase(content, out var buttonsArea);

        _rowRefreshes.Add((snapshot, heroLv, heroXp, heroNext, wave, fuel) =>
        {
            int count = snapshot != null && snapshot.TryGetValue(resourceId, out var c) ? c : 0;
            rowLabel.text = $"{label}   <color=#E6C66A>Hiện có: {count:N0}</color>";
        });

        for (int i = 0; i < actions.Length; i++)
        {
            var act = actions[i];
            CreateRowButton(buttonsArea, act.text, () =>
            {
                var grants = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { [resourceId] = act.amount };
                _ = ApplyGrantAsync($"{label} +{act.amount:N0}", grants);
            });
        }
    }

    private void AddGroupResourceRow(Transform content, string label, string[] resourceIds, params (string text, int amount)[] actions)
    {
        var rowLabel = CreateRowBase(content, out var buttonsArea);

        _rowRefreshes.Add((snapshot, heroLv, heroXp, heroNext, wave, fuel) =>
        {
            int minVal = int.MaxValue;
            for (int i = 0; i < resourceIds.Length; i++)
            {
                int c = snapshot != null && snapshot.TryGetValue(resourceIds[i], out var v) ? v : 0;
                if (c < minVal) minVal = c;
            }
            if (minVal == int.MaxValue) minVal = 0;
            rowLabel.text = $"{label}   <color=#E6C66A>Min/loại: {minVal:N0}</color>";
        });

        for (int i = 0; i < actions.Length; i++)
        {
            var act = actions[i];
            CreateRowButton(buttonsArea, act.text, () =>
            {
                var grants = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int j = 0; j < resourceIds.Length; j++) grants[resourceIds[j]] = act.amount;
                _ = ApplyGrantAsync($"{label} +{act.amount:N0}", grants);
            });
        }
    }

    private void AddHeroXpRow(Transform content)
    {
        var rowLabel = CreateRowBase(content, out var buttonsArea);

        _rowRefreshes.Add((snapshot, heroLv, heroXp, heroNext, wave, fuel) =>
        {
            rowLabel.text = $"Hero XP   <color=#E6C66A>Lv {heroLv} ({heroXp:N0}/{heroNext:N0})</color>";
        });

        var amounts = new[] { ("+200", 200), ("+1K", 1000), ("+5K", 5000) };
        for (int i = 0; i < amounts.Length; i++)
        {
            var act = amounts[i];
            CreateRowButton(buttonsArea, act.Item1, () =>
            {
                _ = ApplyGrantAsync($"Hero XP +{act.Item2:N0}", null, addHeroXp: act.Item2);
            });
        }
    }

    private void AddTicketsRow(Transform content)
    {
        var rowLabel = CreateRowBase(content, out var buttonsArea);

        _rowRefreshes.Add((snapshot, heroLv, heroXp, heroNext, wave, fuel) =>
        {
            rowLabel.text = $"Wave Tickets (R-33) & Light Fuel   <color=#E6C66A>Wave: {wave:N0} | Fuel: {fuel:N0}</color>";
        });

        var amounts = new[] { ("+5", 5), ("+20", 20) };
        for (int i = 0; i < amounts.Length; i++)
        {
            var act = amounts[i];
            CreateRowButton(buttonsArea, act.Item1, () =>
            {
                _ = ApplyGrantAsync($"Wave & Fuel +{act.Item2}", null, addWaveTickets: act.Item2, addLightFuel: act.Item2);
            });
        }
    }

    private TextMeshProUGUI CreateRowBase(Transform content, out Transform buttonsArea)
    {
        var rowGo = CreateUiObject("CheatRow", content);
        var rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.sizeDelta = new Vector2(0f, 54f);
        var le = rowGo.AddComponent<LayoutElement>();
        le.minHeight = 54f;
        le.preferredHeight = 54f;
        var rowImg = rowGo.AddComponent<Image>();
        rowImg.color = RowBgColor;

        var label = CreateText("Label", rowGo.transform, "", 20, FontStyles.Normal, TextPrimaryColor, TextAlignmentOptions.Left);
        var labelRt = label.rectTransform;
        labelRt.anchorMin = new Vector2(0f, 0f);
        labelRt.anchorMax = new Vector2(0.58f, 1f);
        labelRt.offsetMin = new Vector2(18f, 0f);
        labelRt.offsetMax = new Vector2(-8f, 0f);

        var btnsGo = CreateUiObject("Buttons", rowGo.transform);
        var btnsRt = btnsGo.GetComponent<RectTransform>();
        btnsRt.anchorMin = new Vector2(0.58f, 0f);
        btnsRt.anchorMax = new Vector2(1f, 1f);
        btnsRt.offsetMin = new Vector2(0f, 6f);
        btnsRt.offsetMax = new Vector2(-12f, -6f);

        var hlg = btnsGo.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        buttonsArea = btnsGo.transform;
        return label;
    }

    private void CreateRowButton(Transform parent, string text, Action onClick)
    {
        var btn = CreateButton($"Btn_{text}", parent, text, 19, ButtonBgColor, onClick);
        var rt = btn.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(124f, 40f);
        var le = btn.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 112f;
        le.preferredWidth = 124f;
    }

    private void BuildFooterCustomBar(Transform panel)
    {
        var footerGo = CreateUiObject("FooterCustom", panel);
        var footerRt = footerGo.GetComponent<RectTransform>();
        footerRt.anchorMin = new Vector2(0f, 0f);
        footerRt.anchorMax = new Vector2(1f, 0f);
        footerRt.pivot = new Vector2(0.5f, 0f);
        footerRt.anchoredPosition = new Vector2(0f, 18f);
        footerRt.sizeDelta = new Vector2(-44f, 62f);
        var footerImg = footerGo.AddComponent<Image>();
        footerImg.color = HeaderBgColor;
        AddOutline(footerGo, GoldColor, new Vector2(1f, -1f));

        var prefix = CreateText("CustomLabel", footerGo.transform, "ID tùy chọn:", 20, FontStyles.Bold, GoldColor, TextAlignmentOptions.Left);
        var prefixRt = prefix.rectTransform;
        prefixRt.anchorMin = new Vector2(0f, 0f);
        prefixRt.anchorMax = new Vector2(0f, 1f);
        prefixRt.pivot = new Vector2(0f, 0.5f);
        prefixRt.anchoredPosition = new Vector2(18f, 0f);
        prefixRt.sizeDelta = new Vector2(145f, 0f);

        _customIdInput = CreateInputField("CustomIdInput", footerGo.transform, "R-01", TMP_InputField.ContentType.Standard);
        var idRt = _customIdInput.GetComponent<RectTransform>();
        idRt.anchorMin = new Vector2(0f, 0.5f);
        idRt.anchorMax = new Vector2(0f, 0.5f);
        idRt.pivot = new Vector2(0f, 0.5f);
        idRt.anchoredPosition = new Vector2(170f, 0f);
        idRt.sizeDelta = new Vector2(220f, 42f);

        var amtLabel = CreateText("AmountLabel", footerGo.transform, "Số lượng:", 20, FontStyles.Bold, GoldColor, TextAlignmentOptions.Left);
        var amtLabelRt = amtLabel.rectTransform;
        amtLabelRt.anchorMin = new Vector2(0f, 0f);
        amtLabelRt.anchorMax = new Vector2(0f, 1f);
        amtLabelRt.pivot = new Vector2(0f, 0.5f);
        amtLabelRt.anchoredPosition = new Vector2(414f, 0f);
        amtLabelRt.sizeDelta = new Vector2(120f, 0f);

        _customAmountInput = CreateInputField("CustomAmountInput", footerGo.transform, "10000", TMP_InputField.ContentType.IntegerNumber);
        var amtRt = _customAmountInput.GetComponent<RectTransform>();
        amtRt.anchorMin = new Vector2(0f, 0.5f);
        amtRt.anchorMax = new Vector2(0f, 0.5f);
        amtRt.pivot = new Vector2(0f, 0.5f);
        amtRt.anchoredPosition = new Vector2(534f, 0f);
        amtRt.sizeDelta = new Vector2(220f, 42f);

        var addBtn = CreateButton("CustomAddButton", footerGo.transform, "ADD", 22, ButtonAccentColor, OnCustomAddClicked);
        var addRt = addBtn.GetComponent<RectTransform>();
        addRt.anchorMin = new Vector2(1f, 0.5f);
        addRt.anchorMax = new Vector2(1f, 0.5f);
        addRt.pivot = new Vector2(1f, 0.5f);
        addRt.anchoredPosition = new Vector2(-18f, 0f);
        addRt.sizeDelta = new Vector2(160f, 44f);
    }

    private void OnCustomAddClicked()
    {
        var id = _customIdInput != null ? _customIdInput.text?.Trim() : string.Empty;
        var amtText = _customAmountInput != null ? _customAmountInput.text?.Trim() : string.Empty;
        if (string.IsNullOrEmpty(id))
        {
            SetStatus("Vui lòng nhập Resource ID (ví dụ: R-01, R-29, BP|E-01).", new Color(1f, 0.55f, 0.45f, 1f));
            return;
        }
        if (!int.TryParse(amtText, out int amount) || amount <= 0)
        {
            SetStatus("Số lượng phải là số nguyên dương > 0.", new Color(1f, 0.55f, 0.45f, 1f));
            return;
        }

        var grants = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { [id] = amount };
        _ = ApplyGrantAsync($"{id} +{amount:N0}", grants);
    }

    private async Task ApplyFullPackAsync()
    {
        if (_isBusy) return;
        _isBusy = true;
        try
        {
            var rpcClient = GetActiveRpcClient();
            if (rpcClient == null)
            {
                SetStatus("Chưa khởi tạo ServerController offline.", new Color(1f, 0.55f, 0.45f, 1f));
                return;
            }

            await rpcClient.DevGrantFullPack(Common.gameConfig?.Session);
            await ReloadLiveUiStateAsync();
            RefreshLiveCounts();
            SetStatus("Đã cộng FULL PACK — Lưu & cập nhật UI thành công!", TextSuccessColor);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            SetStatus($"Lỗi: {e.Message}", new Color(1f, 0.45f, 0.45f, 1f));
        }
        finally
        {
            _isBusy = false;
        }
    }

    private async Task ApplyGrantAsync(
        string summary,
        IDictionary<string, int> grants,
        int addHeroXp = 0,
        int addWaveTickets = 0,
        int addLightFuel = 0)
    {
        if (_isBusy) return;
        _isBusy = true;
        try
        {
            var rpcClient = GetActiveRpcClient();
            if (rpcClient == null)
            {
                SetStatus("Chưa khởi tạo ServerController offline.", new Color(1f, 0.55f, 0.45f, 1f));
                return;
            }

            await rpcClient.DevGrantResources(Common.gameConfig?.Session, grants, addHeroXp, addWaveTickets, addLightFuel);
            await ReloadLiveUiStateAsync();
            RefreshLiveCounts();
            SetStatus($"Đã cộng {summary} — Lưu & cập nhật UI thành công!", TextSuccessColor);
        }
        catch (Exception e)
        {
            Logger.Exception(e);
            SetStatus($"Lỗi: {e.Message}", new Color(1f, 0.45f, 0.45f, 1f));
        }
        finally
        {
            _isBusy = false;
        }
    }

    private static IRpcClient GetActiveRpcClient()
    {
        return ServerController.Instance?.RpcClient;
    }

    private static async Task ReloadLiveUiStateAsync()
    {
        if (GQLController.Instance != null)
        {
            await GQLController.Instance.ReloadOwner();
        }

        if (Common.gameConfig?.GameStorage != null)
        {
            await GameStorage.ReloadResourceByCategories(new List<ResourceCategories>
            {
                ResourceCategories.Resource,
                ResourceCategories.Blueprint,
                ResourceCategories.MainHall,
                ResourceCategories.Xp
            });
        }
    }

    private void RefreshLiveCounts()
    {
        var rpcClient = GetActiveRpcClient();
        Dictionary<string, int> snapshot = null;
        int heroLv = 1, heroXp = 0, heroNext = 100, wave = 0, fuel = 0;

        if (rpcClient != null)
        {
            snapshot = rpcClient.DevGetResourceSnapshot(out heroLv, out heroXp, out heroNext, out wave, out fuel);
        }

        for (int i = 0; i < _rowRefreshes.Count; i++)
        {
            _rowRefreshes[i]?.Invoke(snapshot, heroLv, heroXp, heroNext, wave, fuel);
        }
    }

    private void SetStatus(string msg, Color color)
    {
        if (_statusText == null) return;
        _statusText.text = msg;
        _statusText.color = color;
    }

    #region UI Factory Helpers

    private static FontStyles TextStyles(FontStyles style) => style;

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddOutline(GameObject target, Color color, Vector2 distance)
    {
        var outline = target.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
    }

    private TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        int fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        var go = CreateUiObject(name, parent);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) tmp.font = _font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        return tmp;
    }

    private Button CreateButton(string name, Transform parent, string label, int fontSize, Color bgColor, Action onClick)
    {
        var go = CreateUiObject(name, parent);
        var img = go.AddComponent<Image>();
        img.color = bgColor;
        AddOutline(go, GoldColor, new Vector2(1f, -1f));

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.12f, 0.96f, 1f);
        colors.pressedColor = new Color(0.82f, 0.76f, 0.62f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            SoundManager.Instance?.PlaySfx(SfxClips.Click);
            onClick?.Invoke();
        });

        var txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, TextPrimaryColor, TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform);
        return btn;
    }

    private TMP_InputField CreateInputField(string name, Transform parent, string defaultText, TMP_InputField.ContentType contentType)
    {
        var go = CreateUiObject(name, parent);
        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.04f, 0.03f, 1f);
        AddOutline(go, GoldColor, new Vector2(1f, -1f));

        var textArea = CreateUiObject("Text Area", go.transform);
        var areaRt = textArea.GetComponent<RectTransform>();
        StretchFull(areaRt);
        areaRt.offsetMin = new Vector2(10f, 4f);
        areaRt.offsetMax = new Vector2(-10f, -4f);
        textArea.AddComponent<RectMask2D>();

        var text = CreateText("Text", textArea.transform, "", 20, FontStyles.Normal, TextPrimaryColor, TextAlignmentOptions.Left);
        StretchFull(text.rectTransform);

        var placeholder = CreateText("Placeholder", textArea.transform, defaultText, 20, FontStyles.Italic, new Color(0.6f, 0.55f, 0.45f, 0.7f), TextAlignmentOptions.Left);
        StretchFull(placeholder.rectTransform);

        var input = go.AddComponent<TMP_InputField>();
        input.textViewport = areaRt;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.contentType = contentType;
        input.text = defaultText;
        input.targetGraphic = bg;
        return input;
    }

    #endregion
}
