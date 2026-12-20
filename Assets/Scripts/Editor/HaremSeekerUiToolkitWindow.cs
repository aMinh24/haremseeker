#if UNITY_EDITOR
using System.Collections.Generic;
using HaremSeeker.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaremSeeker.EditorTools
{
    /// <summary>
    /// UI Toolkit Editor Inspector for HaremSeeker's 12 Dual-Purpose Cards, 6 Heroines, 6 Combo Powers,
    /// and Play-Mode quick-jump buttons for UI-01..UI-10.
    /// </summary>
    public class HaremSeekerUiToolkitWindow : EditorWindow
    {
        private enum CatalogTab { Cards, Heroes, Powers }
        private CatalogTab _activeTab = CatalogTab.Cards;

        private UnityEngine.UIElements.Label _statusLabel;
        private UnityEngine.UIElements.ListView _listView;
        private UnityEngine.UIElements.VisualElement _detailBox;
        private readonly List<object> _items = new List<object>();

        [MenuItem("HaremSeeker/UI & Card Inspector (UI Toolkit)")]
        public static void OpenWindow()
        {
            var win = GetWindow<HaremSeekerUiToolkitWindow>();
            win.titleContent = new GUIContent("HaremSeeker Inspector");
            win.minSize = new Vector2(620, 520);
            win.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.backgroundColor = new Color(0.059f, 0.106f, 0.200f);
            root.style.color = new Color(0.957f, 0.969f, 0.988f);
            root.style.paddingLeft = 14;
            root.style.paddingRight = 14;
            root.style.paddingTop = 12;
            root.style.paddingBottom = 12;

            // Header
            var header = new UnityEngine.UIElements.VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            header.style.paddingBottom = 8;
            header.style.marginBottom = 8;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(0.910f, 0.769f, 0.416f, 0.55f);

            var title = new UnityEngine.UIElements.Label("HAREMSEEKER  •  UI & CARD INSPECTOR (UI TOOLKIT)");
            title.style.fontSize = 16;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = new Color(0.910f, 0.769f, 0.416f);
            header.Add(title);

            _statusLabel = new UnityEngine.UIElements.Label("Ready");
            _statusLabel.style.fontSize = 11;
            _statusLabel.style.color = new Color(0.298f, 0.878f, 1.0f);
            header.Add(_statusLabel);
            root.Add(header);

            // Play-Mode Quick-Jump Toolbar (UI-01 .. UI-10)
            var navLabel = new UnityEngine.UIElements.Label("PLAY-MODE QUICK JUMP (UI-01 .. UI-10)");
            navLabel.style.fontSize = 10;
            navLabel.style.color = new Color(0.608f, 0.690f, 0.820f);
            navLabel.style.marginBottom = 4;
            root.Add(navLabel);

            var navRow = new UnityEngine.UIElements.VisualElement();
            navRow.style.flexDirection = FlexDirection.Row;
            navRow.style.flexWrap = Wrap.Wrap;
            navRow.style.marginBottom = 10;

            AddJumpButton(navRow, "UI-01 Title", () => JumpScreen(UIScreenId.UI01_Title));
            AddJumpButton(navRow, "UI-02 Lobby", () => JumpScreen(UIScreenId.UI02_Lobby));
            AddJumpButton(navRow, "UI-03 Squad", () => JumpScreen(UIScreenId.UI03_Squad));
            AddJumpButton(navRow, "UI-04 Hero", () => JumpScreen(UIScreenId.UI04_HeroDetail));
            AddJumpButton(navRow, "UI-05 Deck", () => JumpScreen(UIScreenId.UI05_Deck));
            AddJumpButton(navRow, "UI-06 Map", () => JumpScreen(UIScreenId.UI06_SkyMap));
            AddJumpButton(navRow, "UI-07 Reward", () => JumpModal(NodeModalMode.RewardSelect));
            AddJumpButton(navRow, "UI-08 Battle", () => JumpScreen(UIScreenId.UI08_Battle));
            AddJumpButton(navRow, "UI-09 Result", () => JumpResult());
            AddJumpButton(navRow, "UI-10 Perf", () => TogglePerfHud());
            root.Add(navRow);

            // Tab Strip
            var tabs = new UnityEngine.UIElements.VisualElement();
            tabs.style.flexDirection = FlexDirection.Row;
            tabs.style.marginBottom = 8;
            AddTabButton(tabs, "12 Dual-Cards", CatalogTab.Cards);
            AddTabButton(tabs, "6 Heroines", CatalogTab.Heroes);
            AddTabButton(tabs, "6 Combo Powers", CatalogTab.Powers);
            root.Add(tabs);

            // Split Content: ListView on left, Detail Box on right
            var split = new UnityEngine.UIElements.VisualElement();
            split.style.flexDirection = FlexDirection.Row;
            split.style.flexGrow = 1;

            _listView = new UnityEngine.UIElements.ListView();
            _listView.style.width = new Length(52, LengthUnit.Percent);
            _listView.style.backgroundColor = new Color(0.08f, 0.14f, 0.25f);
            _listView.style.borderTopLeftRadius = 6;
            _listView.style.borderTopRightRadius = 6;
            _listView.style.borderBottomLeftRadius = 6;
            _listView.style.borderBottomRightRadius = 6;
            _listView.style.borderTopWidth = 1;
            _listView.style.borderBottomWidth = 1;
            _listView.style.borderLeftWidth = 1;
            _listView.style.borderRightWidth = 1;
            var borderCol = new Color(0.298f, 0.878f, 1.0f, 0.35f);
            _listView.style.borderTopColor = borderCol;
            _listView.style.borderBottomColor = borderCol;
            _listView.style.borderLeftColor = borderCol;
            _listView.style.borderRightColor = borderCol;
            _listView.fixedItemHeight = 36;
            _listView.makeItem = () =>
            {
                var row = new UnityEngine.UIElements.Label();
                row.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.style.paddingLeft = 10;
                row.style.fontSize = 12;
                row.style.color = new Color(0.957f, 0.969f, 0.988f);
                return row;
            };
            _listView.bindItem = (el, idx) =>
            {
                var lbl = (UnityEngine.UIElements.Label)el;
                object item = _items[idx];
                if (item is CardDef c)
                    lbl.text = $"[{c.cost}E] {c.title}  ({c.stars}★ {c.element})";
                else if (item is HeroDef h)
                    lbl.text = $"{h.id}  {h.name}  •  {h.role} ({h.element})";
                else if (item is PowerDef p)
                    lbl.text = $"{p.id}  {p.name}  ({p.element})";
            };
            _listView.selectionChanged += OnSelectionChanged;
            split.Add(_listView);

            _detailBox = new UnityEngine.UIElements.VisualElement();
            _detailBox.style.flexGrow = 1;
            _detailBox.style.marginLeft = 10;
            _detailBox.style.paddingLeft = 12;
            _detailBox.style.paddingRight = 12;
            _detailBox.style.paddingTop = 10;
            _detailBox.style.paddingBottom = 10;
            _detailBox.style.backgroundColor = new Color(0.102f, 0.169f, 0.298f);
            _detailBox.style.borderTopLeftRadius = 6;
            _detailBox.style.borderTopRightRadius = 6;
            _detailBox.style.borderBottomLeftRadius = 6;
            _detailBox.style.borderBottomRightRadius = 6;
            _detailBox.style.borderTopWidth = 1;
            _detailBox.style.borderBottomWidth = 1;
            _detailBox.style.borderLeftWidth = 1;
            _detailBox.style.borderRightWidth = 1;
            var goldBorder = new Color(0.910f, 0.769f, 0.416f, 0.45f);
            _detailBox.style.borderTopColor = goldBorder;
            _detailBox.style.borderBottomColor = goldBorder;
            _detailBox.style.borderLeftColor = goldBorder;
            _detailBox.style.borderRightColor = goldBorder;
            split.Add(_detailBox);

            root.Add(split);
            RefreshList();
        }

        private void AddJumpButton(VisualElement parent, string label, System.Action onClick)
        {
            var btn = new UnityEngine.UIElements.Button(onClick) { text = label };
            btn.style.marginRight = 4;
            btn.style.marginBottom = 4;
            btn.style.height = 24;
            btn.style.fontSize = 11;
            btn.style.backgroundColor = new Color(0.12f, 0.24f, 0.40f);
            btn.style.color = new Color(0.95f, 0.97f, 1.0f);
            btn.style.borderTopLeftRadius = 4;
            btn.style.borderTopRightRadius = 4;
            btn.style.borderBottomLeftRadius = 4;
            btn.style.borderBottomRightRadius = 4;
            parent.Add(btn);
        }

        private void AddTabButton(VisualElement parent, string label, CatalogTab tab)
        {
            var btn = new UnityEngine.UIElements.Button(() => { _activeTab = tab; RefreshList(); }) { text = label };
            btn.style.marginRight = 6;
            btn.style.height = 28;
            btn.style.paddingLeft = 12;
            btn.style.paddingRight = 12;
            btn.style.backgroundColor = new Color(0.16f, 0.26f, 0.44f);
            btn.style.color = new Color(0.910f, 0.769f, 0.416f);
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            parent.Add(btn);
        }

        private void RefreshList()
        {
            _items.Clear();
            if (_activeTab == CatalogTab.Cards) _items.AddRange(DemoUIDataCatalog.Cards);
            else if (_activeTab == CatalogTab.Heroes) _items.AddRange(DemoUIDataCatalog.Heroes);
            else _items.AddRange(DemoUIDataCatalog.Powers);

            _listView.itemsSource = _items;
            _listView.Rebuild();
            if (_items.Count > 0)
            {
                _listView.selectedIndex = 0;
                RenderDetail(_items[0]);
            }
        }

        private void OnSelectionChanged(IEnumerable<object> selected)
        {
            foreach (var obj in selected)
            {
                RenderDetail(obj);
                break;
            }
        }

        private void RenderDetail(object obj)
        {
            _detailBox.Clear();
            if (obj is CardDef c)
            {
                AddDetailLine(c.title, 16, new Color(0.910f, 0.769f, 0.416f), true);
                AddDetailLine($"{c.id}  •  Cost {c.cost} Energy  •  {c.stars}★  •  {c.element}", 11, new Color(0.298f, 0.878f, 1.0f));
                AddDetailSpacer();
                AddDetailLine($"UNIT HALF: {c.uhName}", 12, Color.white, true);
                AddDetailLine(c.uhDesc, 12, new Color(0.84f, 0.90f, 0.98f));
                AddDetailSpacer();
                AddDetailLine($"TERRAIN HALF: {c.thName}", 12, new Color(0.910f, 0.769f, 0.416f), true);
                AddDetailLine(c.thDesc, 12, new Color(0.84f, 0.90f, 0.98f));
                AddDetailSpacer();
                AddDetailLine($"Mock Combat: DMG {c.mockDmg}  |  BLK {c.mockBlk}  |  HEAL {c.mockHeal}", 11, new Color(0.608f, 0.690f, 0.820f));
                AddDetailLine($"Target Mode: {(c.mockAoe ? "ALL Enemies (AoE)" : "Single Target")}", 11, new Color(0.608f, 0.690f, 0.820f));
            }
            else if (obj is HeroDef h)
            {
                AddDetailLine($"{h.name} — {h.role}", 16, new Color(0.910f, 0.769f, 0.416f), true);
                AddDetailLine($"{h.id}  •  {h.element}  •  {h.stars}★", 11, new Color(0.298f, 0.878f, 1.0f));
                AddDetailSpacer();
                AddDetailLine($"HP: {h.hp}   ATK: {h.atk}   SPD: {h.spd}   BLK: {h.blk}", 12, Color.white, true);
                AddDetailSpacer();
                AddDetailLine($"Passive — {h.passiveName}: {h.passiveDesc}", 11, new Color(0.86f, 0.91f, 0.98f));
                AddDetailLine($"Star — {h.starSkillName}: {h.starSkillDesc}", 11, new Color(0.298f, 0.878f, 1.0f));
                AddDetailLine($"Sun — {h.sunSkillName}: {h.sunSkillDesc}", 11, new Color(0.910f, 0.769f, 0.416f));
                AddDetailSpacer();
                AddDetailLine($"Lore: {h.lore}", 11, new Color(0.608f, 0.690f, 0.820f));
            }
            else if (obj is PowerDef p)
            {
                AddDetailLine(p.name, 16, new Color(0.910f, 0.769f, 0.416f), true);
                AddDetailLine($"{p.id}  •  {p.element}  •  Default: {(p.activeByDefault ? "ACTIVE" : "LOCKED")}", 11, new Color(0.298f, 0.878f, 1.0f));
                AddDetailSpacer();
                AddDetailLine(p.effectDesc, 13, Color.white);
            }
        }

        private void AddDetailLine(string text, int size, Color color, bool bold = false)
        {
            var lbl = new UnityEngine.UIElements.Label(text);
            lbl.style.fontSize = size;
            lbl.style.color = color;
            lbl.style.whiteSpace = WhiteSpace.Normal;
            lbl.style.marginBottom = 4;
            if (bold) lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            _detailBox.Add(lbl);
        }

        private void AddDetailSpacer()
        {
            var sp = new UnityEngine.UIElements.VisualElement();
            sp.style.height = 8;
            _detailBox.Add(sp);
        }

        private UINavigationController FindNav()
        {
            var nav = Object.FindFirstObjectByType<UINavigationController>();
            if (nav == null) _statusLabel.text = "Open HaremSeeker_Main.unity";
            return nav;
        }

        private void JumpScreen(UIScreenId id)
        {
            if (!Application.isPlaying) { _statusLabel.text = "Enter Play Mode to jump"; return; }
            var nav = FindNav();
            if (nav != null) { nav.ShowScreen(id); _statusLabel.text = $"Jumped: {id}"; }
        }

        private void JumpModal(NodeModalMode mode)
        {
            if (!Application.isPlaying) { _statusLabel.text = "Enter Play Mode to jump"; return; }
            var nav = FindNav();
            if (nav != null) { nav.OpenNodeModal(mode); _statusLabel.text = $"Modal: {mode}"; }
        }

        private void JumpResult()
        {
            if (!Application.isPlaying) { _statusLabel.text = "Enter Play Mode to jump"; return; }
            var nav = FindNav();
            if (nav != null) { nav.ShowResultModal(true, 3, 2, 12); _statusLabel.text = "Result Modal"; }
        }

        private void TogglePerfHud()
        {
            if (!Application.isPlaying) { _statusLabel.text = "Enter Play Mode first"; return; }
            var nav = FindNav();
            if (nav != null) { nav.TogglePerfHud(); _statusLabel.text = "Toggled Perf HUD"; }
        }
    }
}
#endif
