using System;
using DG.Tweening;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Reusable Dual-Purpose Card widget (UnitHalf top + TerrainHalf bottom) for Library, Rewards, and Battle Hand.
    /// </summary>
    [DisallowMultipleComponent]
    public class DualCardView : MonoBehaviour
    {
        [SerializeField] private RectTransform rootRect;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private UnityEngine.UI.Button rootButton;
        [SerializeField] private UnityEngine.UI.Image selectionGlow;
        [SerializeField] private UnityEngine.UI.Image frameImage;
        [SerializeField] private UnityEngine.UI.Image energyOrb;
        [SerializeField] private TMPro.TextMeshProUGUI energyText;
        [SerializeField] private UnityEngine.UI.Image elementGem;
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
        private Action<CardDef> _onClick;
        private float _baseY;
        private float _baseRotZ;
        private float _baseScale = 1f;
        private bool _selected;

        public CardDef Card => _card;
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

        public void WireRefs(
            RectTransform rt, CanvasGroup cg, UnityEngine.UI.Button btn,
            UnityEngine.UI.Image glow, UnityEngine.UI.Image frame,
            UnityEngine.UI.Image orb, TMPro.TextMeshProUGUI energy,
            UnityEngine.UI.Image elem, TMPro.TextMeshProUGUI title,
            UnityEngine.UI.Image topIcon, TMPro.TextMeshProUGUI topLabel, TMPro.TextMeshProUGUI topDesc,
            UnityEngine.UI.Image botIcon, TMPro.TextMeshProUGUI botLabel, TMPro.TextMeshProUGUI botDesc)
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
            _onClick = onClick;

            if (card == null) return;

            if (frameImage != null && atlas != null)
            {
                Sprite f = atlas.Get(UIPalette.StarFrameKey(card.stars));
                if (f != null) frameImage.sprite = f;
            }
            if (elementGem != null && atlas != null)
            {
                Sprite e = atlas.Get(UIPalette.ElementIconKey(card.element));
                if (e != null) elementGem.sprite = e;
            }
            if (uhIcon != null && atlas != null)
            {
                Sprite u = atlas.Get(card.uhIconKey);
                if (u != null) uhIcon.sprite = u;
            }
            if (thIcon != null && atlas != null)
            {
                Sprite t = atlas.Get(card.thIconKey);
                if (t != null) thIcon.sprite = t;
            }
            if (energyText != null) energyText.text = card.cost.ToString();
            if (titleText != null) titleText.text = card.title;
            if (uhLabel != null) uhLabel.text = card.uhName;
            if (uhDesc != null) uhDesc.text = card.uhDesc;
            if (thLabel != null) thLabel.text = card.thName;
            if (thDesc != null) thDesc.text = card.thDesc;

            if (rootButton != null)
            {
                rootButton.onClick.RemoveListener(HandleClick);
                rootButton.onClick.AddListener(HandleClick);
            }

            SetSelected(false);
            SetInteractable(true);
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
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
            if (rootButton != null) rootButton.interactable = canPlay;
            if (canvasGroup != null) canvasGroup.alpha = canPlay ? 1f : 0.48f;
            if (energyOrb != null) energyOrb.color = canPlay ? Color.white : UIPalette.Muted;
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
            if (lifted)
                UITweenHelper.LiftCard(RootRect, _baseY + 26f, 0f, _baseScale * 1.12f, 0.16f);
            else
                UITweenHelper.LiftCard(RootRect, _baseY, _baseRotZ, _baseScale, 0.16f);
        }

        private void HandleClick()
        {
            UITweenHelper.PunchButton(RootRect, 0.08f, 0.16f);
            _onClick?.Invoke(_card);
        }
    }
}
