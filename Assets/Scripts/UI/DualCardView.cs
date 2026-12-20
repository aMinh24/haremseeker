using System;
using DG.Tweening;
using Game.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Reusable Dual-Purpose Card widget (UnitHalf top + TerrainHalf bottom) for Library, Rewards, Pile Viewer, and Battle Hand.
    /// Supports both CardDef (meta screens) and real Game.Core.CardInstanceSnapshot (battle) with drag-drop targeting.
    /// </summary>
    [DisallowMultipleComponent]
    public class DualCardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform rootRect;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Button rootButton;
        [SerializeField] private UnityEngine.UI.Image selectionGlow;
        [SerializeField] private UnityEngine.UI.Image frameImage;
        [SerializeField] private UnityEngine.UI.Image energyOrb;
        [SerializeField] private TMPro.TextMeshProUGUI energyText;
        [SerializeField] private UnityEngine.UI.Image elementGem;
        [SerializeField] private UnityEngine.UI.Image titleScrim;
        [SerializeField] private TMPro.TextMeshProUGUI titleText;

        [Header("Unit Half (Top)")]
        [SerializeField] private UnityEngine.UI.Image uhIcon;
        [SerializeField] private TMPro.TextMeshProUGUI uhLabel;
        [SerializeField] private TMPro.TextMeshProUGUI uhDesc;

        [Header("Terrain Half (Bottom)")]
        [SerializeField] private UnityEngine.UI.Image thIcon;
        [SerializeField] private TMPro.TextMeshProUGUI thLabel;
        [SerializeField] private TMPro.TextMeshProUGUI thDesc;

        private CardDef _card;
        private CardInstanceSnapshot _snapshot;
        private DualPurposeCardDefinition _coreDef;
        private Action<CardDef> _onClick;
        private Action<CardInstanceSnapshot> _onSnapshotClick;
        private Action<DualPurposeCardDefinition> _onCoreDefClick;
        private Action<DualCardView, PointerEventData> _onBeginDrag;
        private Action<DualCardView, PointerEventData> _onDrag;
        private Action<DualCardView, PointerEventData> _onEndDrag;
        private Action<DualCardView, bool> _onHover;

        private float _baseY;
        private float _baseRotZ;
        private float _baseScale = 1f;
        private bool _selected;
        private bool _lifted;
        private bool _compact;
        private bool _forceShowTitle;
        private bool _interactable = true;
        private bool _dragEnabled;
        private bool _isDragging;

        public CardDef Card => _card;
        public CardInstanceSnapshot Snapshot => _snapshot;
        public DualPurposeCardDefinition CoreDefinition => _coreDef;
        public RectTransform RootRect => rootRect != null ? rootRect : (RectTransform)transform;

        private void Awake()
        {
            if (rootRect == null) rootRect = GetComponent<RectTransform>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (rootButton != null)
            {
                rootButton.onClick.RemoveListener(HandleClick);
                rootButton.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (rootRect != null) rootRect.DOKill();
            if (selectionGlow != null) selectionGlow.DOKill();
        }

        public void WireRefs(
            RectTransform rt, CanvasGroup cg, UnityEngine.UI.Button btn,
            UnityEngine.UI.Image glow, UnityEngine.UI.Image frame,
            UnityEngine.UI.Image orb, TMPro.TextMeshProUGUI energy,
            UnityEngine.UI.Image elem, TMPro.TextMeshProUGUI title,
            UnityEngine.UI.Image topIcon, TMPro.TextMeshProUGUI topLabel, TMPro.TextMeshProUGUI topDesc,
            UnityEngine.UI.Image botIcon, TMPro.TextMeshProUGUI botLabel, TMPro.TextMeshProUGUI botDesc,
            UnityEngine.UI.Image titleBackdrop = null)
        {
            rootRect = rt;
            canvasGroup = cg;
            rootButton = btn;
            selectionGlow = glow;
            frameImage = frame;
            energyOrb = orb;
            energyText = energy;
            elementGem = elem;
            titleText = title;
            titleScrim = titleBackdrop;
            uhIcon = topIcon;
            uhLabel = topLabel;
            uhDesc = topDesc;
            thIcon = botIcon;
            thLabel = botLabel;
            thDesc = botDesc;
        }

        public void Bind(CardDef card, UIAtlasRefs atlas, Action<CardDef> onClick, bool compact = false)
        {
            _card = card;
            _snapshot = null;
            _coreDef = null;
            _onClick = onClick;
            _onSnapshotClick = null;
            _onCoreDefClick = null;
            _forceShowTitle = false;
            ClearDragHandlers();

            if (card == null) return;

            string uhArtKey = card.uhIconKey;
            string thArtKey = card.thIconKey;
            if (!string.IsNullOrEmpty(card.id) && card.id.StartsWith("CARD_", StringComparison.OrdinalIgnoreCase))
            {
                string suffix = card.id.Substring("CARD_".Length);
                if (int.TryParse(suffix, out int idx) && idx >= 1 && idx <= 12)
                {
                    uhArtKey = $"uh_{idx:D2}";
                    thArtKey = $"th_{idx:D2}";
                }
            }

            ApplyVisuals(
                card.title,
                card.stars,
                card.cost,
                card.element,
                uhArtKey,
                thArtKey,
                card.uhName,
                card.uhDesc,
                card.thName,
                card.thDesc,
                atlas,
                compact);
        }

        public void BindCoreDefinition(
            DualPurposeCardDefinition def,
            UIAtlasRefs atlas,
            Action<DualPurposeCardDefinition> onClick,
            bool compact = false)
        {
            _coreDef = def;
            _card = null;
            _snapshot = null;
            _onCoreDefClick = onClick;
            _onClick = null;
            _onSnapshotClick = null;
            _forceShowTitle = true;
            ClearDragHandlers();

            if (def == null) return;

            string uhKey = ResolveArtKey(def.UnitHalf?.HalfId, def.UnitHalf?.IconKey, "uh_");
            string thKey = ResolveArtKey(def.TerrainHalf?.HalfId, def.TerrainHalf?.IconKey, "th_");
            string elementStr = ResolveCardElement(def);

            ApplyVisuals(
                def.Title,
                def.Stars,
                def.EnergyCost,
                elementStr,
                uhKey,
                thKey,
                def.UnitHalf != null ? def.UnitHalf.Name : "",
                def.UnitHalf != null ? def.UnitHalf.Description : "",
                def.TerrainHalf != null ? def.TerrainHalf.Name : "",
                def.TerrainHalf != null ? def.TerrainHalf.Description : "",
                atlas,
                compact);
        }

        public void BindSnapshot(
            CardInstanceSnapshot snapshot,
            UIAtlasRefs atlas,
            Action<DualCardView, PointerEventData> onBeginDrag = null,
            Action<DualCardView, PointerEventData> onDrag = null,
            Action<DualCardView, PointerEventData> onEndDrag = null,
            Action<DualCardView, bool> onHover = null,
            bool compact = true,
            Action<CardInstanceSnapshot> onSnapshotClick = null)
        {
            _snapshot = snapshot;
            _card = null;
            _coreDef = null;
            _onClick = null;
            _onSnapshotClick = onSnapshotClick;
            _onCoreDefClick = null;
            _forceShowTitle = false;
            _onBeginDrag = onBeginDrag;
            _onDrag = onDrag;
            _onEndDrag = onEndDrag;
            _onHover = onHover;
            _dragEnabled = onBeginDrag != null;

            if (snapshot == null || snapshot.Definition == null) return;
            DualPurposeCardDefinition def = snapshot.Definition;
            string uhKey = ResolveArtKey(def.UnitHalf?.HalfId, def.UnitHalf?.IconKey, "uh_");
            string thKey = ResolveArtKey(def.TerrainHalf?.HalfId, def.TerrainHalf?.IconKey, "th_");
            string elementStr = ResolveCardElement(def);

            ApplyVisuals(
                def.Title,
                def.Stars,
                def.EnergyCost,
                elementStr,
                uhKey,
                thKey,
                def.UnitHalf != null ? def.UnitHalf.Name : "",
                def.UnitHalf != null ? def.UnitHalf.Description : "",
                def.TerrainHalf != null ? def.TerrainHalf.Name : "",
                def.TerrainHalf != null ? def.TerrainHalf.Description : "",
                atlas,
                compact);
        }

        public void ClearDragHandlers()
        {
            _onBeginDrag = null;
            _onDrag = null;
            _onEndDrag = null;
            _onHover = null;
            _dragEnabled = false;
            _isDragging = false;
        }

        private void ApplyVisuals(
            string title, int stars, int cost, string element,
            string uhSpriteKey, string thSpriteKey,
            string uhTitle, string uhDescription,
            string thTitle, string thDescription,
            UIAtlasRefs atlas, bool compact)
        {
            Color elemColor = UIPalette.ElementColor(element);
            if (frameImage != null)
            {
                Sprite f = atlas != null ? atlas.Get(UIPalette.StarFrameKey(stars)) : null;
                if (f != null)
                {
                    frameImage.sprite = f;
                    frameImage.color = Color.white;
                }
                else
                {
                    frameImage.sprite = null;
                    frameImage.color = Color.Lerp(UIPalette.SlateLight, elemColor, 0.50f);
                }
            }
            if (elementGem != null)
            {
                Sprite e = atlas != null ? atlas.Get(UIPalette.ElementIconKey(element)) : null;
                if (e != null)
                {
                    elementGem.sprite = e;
                    elementGem.color = Color.white;
                }
                else
                {
                    elementGem.sprite = null;
                    elementGem.color = elemColor;
                    var elemCode = elementGem.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                    if (elemCode != null) elemCode.text = ShortElementCode(element);
                }
            }
            if (uhIcon != null)
            {
                Sprite u = atlas != null ? (atlas.Get(uhSpriteKey) ?? atlas.Get("ico_uh_01")) : null;
                if (u != null)
                {
                    uhIcon.sprite = u;
                    uhIcon.color = Color.white;
                }
                else
                {
                    uhIcon.sprite = null;
                    uhIcon.color = new Color(0.11f, 0.21f, 0.36f, 1f);
                }
            }
            if (thIcon != null)
            {
                Sprite t = atlas != null ? (atlas.Get(thSpriteKey) ?? atlas.Get("ico_hex_earth")) : null;
                if (t != null)
                {
                    thIcon.sprite = t;
                    thIcon.color = Color.white;
                }
                else
                {
                    thIcon.sprite = null;
                    thIcon.color = Color.Lerp(new Color(0.12f, 0.16f, 0.26f, 1f), elemColor, 0.26f);
                }
            }

            _compact = compact;
            _lifted = false;
            if (energyText != null) energyText.text = cost.ToString();
            if (titleText != null) titleText.text = title;
            if (uhLabel != null)
            {
                uhLabel.text = string.IsNullOrEmpty(uhTitle) ? "UNIT" : $"U: {uhTitle}";
                uhLabel.gameObject.SetActive(true);
                uhLabel.rectTransform.anchorMin = new Vector2(0.04f, compact ? 0.08f : 0.50f);
                uhLabel.rectTransform.anchorMax = new Vector2(0.96f, compact ? 0.92f : 0.96f);
                uhLabel.rectTransform.offsetMin = Vector2.zero;
                uhLabel.rectTransform.offsetMax = Vector2.zero;
            }
            if (uhDesc != null) { uhDesc.text = uhDescription; uhDesc.gameObject.SetActive(!compact); }
            if (thLabel != null)
            {
                thLabel.text = string.IsNullOrEmpty(thTitle) ? "TERRAIN" : $"T: {thTitle}";
                thLabel.gameObject.SetActive(true);
                thLabel.rectTransform.anchorMin = new Vector2(0.04f, compact ? 0.08f : 0.50f);
                thLabel.rectTransform.anchorMax = new Vector2(0.96f, compact ? 0.92f : 0.96f);
                thLabel.rectTransform.offsetMin = Vector2.zero;
                thLabel.rectTransform.offsetMax = Vector2.zero;
            }
            if (thDesc != null) { thDesc.text = thDescription; thDesc.gameObject.SetActive(!compact); }

            if (rootButton != null)
            {
                rootButton.onClick.RemoveListener(HandleClick);
                rootButton.onClick.AddListener(HandleClick);
            }

            SetSelected(false);
            RefreshTitleVisibility();
            SetInteractable(true);
        }

        private static string ShortElementCode(string element)
        {
            switch ((element ?? string.Empty).ToUpperInvariant())
            {
                case "EARTH": return "E";
                case "FIRE":  return "F";
                case "WATER": return "W";
                case "WIND":  return "A";
                case "VOID":  return "V";
                default:      return "*";
            }
        }

        private static string ResolveArtKey(string halfId, string fallbackKey, string prefix)
        {
            if (!string.IsNullOrEmpty(halfId))
            {
                int underscore = halfId.IndexOf('_');
                if (underscore >= 0 && int.TryParse(halfId.Substring(underscore + 1), out int n) && n >= 1 && n <= 12)
                {
                    return $"{prefix}{n:D2}";
                }
            }
            return fallbackKey ?? string.Empty;
        }

        private static string ResolveCardElement(DualPurposeCardDefinition def)
        {
            if (def.TerrainHalf != null && def.TerrainHalf.TransformElement != ElementType.None)
            {
                return def.TerrainHalf.TransformElement.ToString().ToUpperInvariant();
            }
            string id = def.CardId ?? "";
            for (int i = 0; i < DemoUIDataCatalog.Cards.Count; i++)
            {
                if (string.Equals(DemoUIDataCatalog.Cards[i].id, id, StringComparison.OrdinalIgnoreCase))
                    return DemoUIDataCatalog.Cards[i].element;
            }
            if (def.UnitHalf != null)
            {
                switch (def.UnitHalf.HalfId)
                {
                    case "UH_02":
                    case "UH_10":
                    case "UH_11": return "FIRE";
                    case "UH_03":
                    case "UH_05":
                    case "UH_07": return "WATER";
                    case "UH_04":
                    case "UH_08":
                    case "UH_09": return "WIND";
                    default:      return "EARTH";
                }
            }
            return "EARTH";
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            RefreshTitleVisibility();
            if (selectionGlow != null)
            {
                selectionGlow.gameObject.SetActive(selected);
                selectionGlow.DOKill();
                if (selected)
                {
                    Color c = UIPalette.Cyan;
                    c.a = 0.85f;
                    selectionGlow.color = c;
                    selectionGlow.DOFade(0.35f, 0.75f).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
                }
            }
        }

        public void SetInteractable(bool canPlay)
        {
            _interactable = canPlay;
            if (rootButton != null) rootButton.interactable = canPlay;
            if (canvasGroup != null) canvasGroup.alpha = canPlay ? 1f : 0.48f;
            if (energyOrb != null)
            {
                Color activeColor = energyOrb.sprite != null ? Color.white : UIPalette.EnergyGold;
                energyOrb.color = canPlay ? activeColor : UIPalette.Muted;
            }
        }

        public void SetFanPose(Vector2 pos, float rotZ, float scale, bool animate = true)
        {
            _baseY = pos.y;
            _baseRotZ = rotZ;
            _baseScale = scale;
            RectTransform rt = RootRect;
            rt.DOKill();
            if (!animate)
            {
                rt.anchoredPosition = pos;
                rt.localEulerAngles = new Vector3(0f, 0f, rotZ);
                rt.localScale = Vector3.one * scale;
                return;
            }
            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            seq.Join(rt.DOAnchorPos(pos, 0.22f).SetEase(Ease.OutCubic));
            seq.Join(rt.DOLocalRotate(new Vector3(0f, 0f, rotZ), 0.22f).SetEase(Ease.OutCubic));
            seq.Join(rt.DOScale(Vector3.one * scale, 0.22f).SetEase(Ease.OutBack));
        }

        public void SetLift(bool lifted)
        {
            _lifted = lifted;
            RefreshTitleVisibility();
            if (lifted)
                UITweenHelper.LiftCard(RootRect, _baseY + 26f, 0f, _baseScale * 1.08f, 0.14f);
            else
                UITweenHelper.LiftCard(RootRect, _baseY, _baseRotZ, _baseScale, 0.14f);
        }

        public void SetForceShowTitle(bool force)
        {
            _forceShowTitle = force;
            RefreshTitleVisibility();
        }

        private void RefreshTitleVisibility()
        {
            bool rawCleanMode = uhIcon == null || uhIcon.sprite == null;
            bool showTitle = rawCleanMode || _forceShowTitle || !_compact || _selected || _lifted || _isDragging;
            if (titleText != null) titleText.gameObject.SetActive(showTitle);
            if (titleScrim == null && transform != null)
            {
                Transform found = transform.Find("UhArtMask/TitleScrim");
                if (found != null) titleScrim = found.GetComponent<UnityEngine.UI.Image>();
            }
            if (titleScrim != null) titleScrim.gameObject.SetActive(showTitle);
        }

        public void SetDragRaycast(bool allowRaycast)
        {
            if (canvasGroup != null) canvasGroup.blocksRaycasts = allowRaycast;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_dragEnabled) return;
            _isDragging = true;
            RefreshTitleVisibility();
            _onBeginDrag?.Invoke(this, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragEnabled || !_isDragging) return;
            _onDrag?.Invoke(this, eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragEnabled || !_isDragging) return;
            _isDragging = false;
            RefreshTitleVisibility();
            _onEndDrag?.Invoke(this, eventData);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_dragEnabled && _interactable && !_isDragging)
                _onHover?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_dragEnabled && !_isDragging)
                _onHover?.Invoke(this, false);
        }

        private void HandleClick()
        {
            if (_isDragging) return;
            UITweenHelper.PunchButton(RootRect, 0.08f, 0.16f);
            _onClick?.Invoke(_card);
            _onSnapshotClick?.Invoke(_snapshot);
            _onCoreDefClick?.Invoke(_coreDef);
        }
    }
}
