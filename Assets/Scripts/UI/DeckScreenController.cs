using System.Collections.Generic;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// UI-05 Deck & Card Library: top inspector with enlarged DualCardView + separated UH/TH boxes,
    /// middle Star/Element filter bar, bottom ScrollRect 3-col GridLayoutGroup showing 12 Dual-Cards.
    /// </summary>
    public class DeckScreenController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private DualCardView inspectorCard;
        [SerializeField] private TMPro.TextMeshProUGUI inspectorTitle;
        [SerializeField] private TMPro.TextMeshProUGUI uhBoxTitle;
        [SerializeField] private TMPro.TextMeshProUGUI uhBoxDesc;
        [SerializeField] private TMPro.TextMeshProUGUI thBoxTitle;
        [SerializeField] private TMPro.TextMeshProUGUI thBoxDesc;
        [SerializeField] private RectTransform gridContent;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button[] filterButtons = new UnityEngine.UI.Button[7]; // All, 1*, 2*, 3*, Earth, Fire, Water/Wind

        private UINavigationController _nav;
        private readonly List<DualCardView> _cardViews = new List<DualCardView>();
        private int _activeFilter = 0;
        private CardDef _selectedCard;

        public void WireRefs(
            CanvasGroup cg, DualCardView inspector, TMPro.TextMeshProUGUI title,
            TMPro.TextMeshProUGUI uhT, TMPro.TextMeshProUGUI uhD,
            TMPro.TextMeshProUGUI thT, TMPro.TextMeshProUGUI thD,
            RectTransform content, UnityEngine.UI.Button back,
            UnityEngine.UI.Button[] filters, List<DualCardView> pooledCards)
        {
            canvasGroup = cg;
            inspectorCard = inspector;
            inspectorTitle = title;
            uhBoxTitle = uhT; uhBoxDesc = uhD;
            thBoxTitle = thT; thBoxDesc = thD;
            gridContent = content;
            backButton = back;
            filterButtons = filters;
            _cardViews.Clear();
            if (pooledCards != null) _cardViews.AddRange(pooledCards);
        }

        public void Initialize(UINavigationController nav)
        {
            _nav = nav;
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(() => _nav?.ShowScreen(UIScreenId.UI02_Lobby));
            }
            for (int i = 0; i < filterButtons.Length; i++)
            {
                int f = i;
                if (filterButtons[i] != null)
                {
                    filterButtons[i].onClick.RemoveAllListeners();
                    filterButtons[i].onClick.AddListener(() =>
                    {
                        _activeFilter = f;
                        UITweenHelper.PunchButton(filterButtons[f].transform, 0.06f, 0.14f);
                        RefreshFilterVisuals();
                        RefreshGrid();
                    });
                }
            }
            _selectedCard = DemoUIDataCatalog.Cards[0];
        }

        public void Show()
        {
            UITweenHelper.FadeInPanel(canvasGroup, 0.22f);
            if (_selectedCard == null) _selectedCard = DemoUIDataCatalog.Cards[0];
            RefreshFilterVisuals();
            RefreshGrid();
            RefreshInspector();
        }

        public void Hide()
        {
            UITweenHelper.FadeOutPanel(canvasGroup, 0.15f);
        }

        private void RefreshGrid()
        {
            if (_cardViews.Count == 0 && gridContent != null)
            {
                _cardViews.AddRange(gridContent.GetComponentsInChildren<DualCardView>(true));
            }

            List<CardDef> filtered = new List<CardDef>();
            for (int i = 0; i < DemoUIDataCatalog.Cards.Count; i++)
            {
                CardDef c = DemoUIDataCatalog.Cards[i];
                bool match = _activeFilter == 0 ||
                             (_activeFilter == 1 && c.stars == 1) ||
                             (_activeFilter == 2 && c.stars == 2) ||
                             (_activeFilter == 3 && c.stars == 3) ||
                             (_activeFilter == 4 && c.element == "EARTH") ||
                             (_activeFilter == 5 && c.element == "FIRE") ||
                             (_activeFilter == 6 && (c.element == "WATER" || c.element == "WIND"));
                if (match) filtered.Add(c);
            }

            for (int i = 0; i < _cardViews.Count; i++)
            {
                bool active = i < filtered.Count;
                _cardViews[i].gameObject.SetActive(active);
                if (active)
                {
                    CardDef card = filtered[i];
                    _cardViews[i].Bind(card, _nav != null ? _nav.Atlas : null, SelectCard, true);
                    _cardViews[i].SetSelected(_selectedCard != null && card.id == _selectedCard.id);
                }
            }
        }

        private void SelectCard(CardDef card)
        {
            _selectedCard = card;
            RefreshInspector();
            for (int i = 0; i < _cardViews.Count; i++)
            {
                if (_cardViews[i].gameObject.activeSelf && _cardViews[i].Card != null)
                    _cardViews[i].SetSelected(_cardViews[i].Card.id == card.id);
            }
        }

        private void RefreshFilterVisuals()
        {
            if (filterButtons == null) return;
            UIAtlasRefs atlas = _nav != null ? _nav.Atlas : null;
            Sprite goldNorm = atlas != null ? atlas.Get("btn_gold_cta_normal") : null;
            Sprite goldPress = atlas != null ? (atlas.Get("btn_gold_cta_pressed") ?? goldNorm) : null;
            Sprite navyNorm = atlas != null ? atlas.Get("btn_navy_gold_normal") : null;
            Sprite navyPress = atlas != null ? (atlas.Get("btn_navy_gold_pressed") ?? navyNorm) : null;

            for (int i = 0; i < filterButtons.Length; i++)
            {
                UnityEngine.UI.Button b = filterButtons[i];
                if (b == null) continue;
                bool active = i == _activeFilter;
                Sprite norm = active ? goldNorm : navyNorm;
                Sprite press = active ? goldPress : navyPress;
                if (b.image != null)
                {
                    if (norm != null)
                    {
                        b.image.sprite = norm;
                        b.image.color = Color.white;
                        b.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
                        b.spriteState = new UnityEngine.UI.SpriteState { highlightedSprite = norm, pressedSprite = press, selectedSprite = norm };
                    }
                    else
                    {
                        b.image.sprite = null;
                        b.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                        b.image.color = active ? UIPalette.Gold : UIPalette.Slate;
                    }
                }
                var txt = b.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                if (txt != null)
                    txt.color = active ? new Color(0.03f, 0.06f, 0.14f, 1f) : UIPalette.Ivory;
            }
        }

        private void RefreshInspector()
        {
            if (_selectedCard == null) return;
            if (inspectorCard != null)
            {
                inspectorCard.Bind(_selectedCard, _nav != null ? _nav.Atlas : null, null, false);
                UITweenHelper.PunchButton(inspectorCard.transform, 0.04f, 0.16f);
            }
            if (inspectorTitle != null)
                inspectorTitle.text = $"{_selectedCard.title}  •  Cost {_selectedCard.cost}E  •  {_selectedCard.stars}-Star {_selectedCard.element}";
            if (uhBoxTitle != null) uhBoxTitle.text = $"UNIT HALF  —  {_selectedCard.uhName}";
            if (uhBoxDesc != null) uhBoxDesc.text = _selectedCard.uhDesc;
            if (thBoxTitle != null) thBoxTitle.text = $"TERRAIN HALF  —  {_selectedCard.thName}";
            if (thBoxDesc != null) thBoxDesc.text = _selectedCard.thDesc;
        }
    }
}
