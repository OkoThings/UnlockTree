using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    public static class SagaWindow
    {
        static GameObject _root;
        static int _closedFrame = -1;
        public static bool IsOpen => _root && _root.activeSelf;
        public static bool ClosedThisFrame => _closedFrame == Time.frameCount;
        public static void Toggle() { if (IsOpen) Close(); else Open(); }
        // Jotunn's BlockInput frees the cursor and stops the player like the game's own menus; it counts calls,
        // so every Open is paired with exactly one Close.
        public static void Open()
        {
            if (IsOpen) return;
            if (!_root) _root = Ui.Create();
            _root.SetActive(true); Jotunn.Managers.GUIManager.BlockInput(true);
            Ui.Refresh();
        }
        public static void Destroy() { if (_root) Object.Destroy(_root); _root = null; }
        public static void Close()
        {
            if (!IsOpen) return;
            Ui.ClearSearch();
            _root.SetActive(false); _closedFrame = Time.frameCount; Jotunn.Managers.GUIManager.BlockInput(false);
        }
    }

    /// The window's content. Split by concern: Window.Tree.cs (drawing the page, groups), Window.Detail.cs (right
    /// panel), Window.Search.cs, Window.Nav.cs (back, zoom, clicks outside a group).
    static partial class Ui
    {
        const float W = 1180, H = 720, Side = 360;
        static RectTransform _content, _viewport, _detail; static TMP_Text _title, _count, _detailText, _foot;
        static Button _arrangeBtn, _resetBtn; static readonly Dictionary<string, Button> _tabs = new Dictionary<string, Button>();
        static Tree _tree; static Progress _prog; static View _view; static string _theme = "explore", _selected;
        static Dictionary<string, HashSet<string>> _themes; static Tree _themesFor;
        static Dictionary<string, (float c, float r)> _pos;
        public static bool Arranging;
        static string _popup;   // the open group: its members float above the tree, the layout doesn't move
        // what a click changes without redrawing the whole page (a full Draw rebuilds hundreds of tiles: ~300 ms)
        static readonly Dictionary<string, RectTransform> _widgets = new Dictionary<string, RectTransform>();
        static readonly Dictionary<string, TMP_Text> _marks = new Dictionary<string, TMP_Text>();
        static GameObject _selMark, _popupGo;

        // ---------- construction ----------
        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static RectTransform Place(RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        { r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = oMin; r.offsetMax = oMax; return r; }
        static Image Img(RectTransform r, Color c, Sprite s = null)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.sprite = s;
            if (s) i.type = Image.Type.Sliced;
            return i;
        }
        static TMP_Text Txt(RectTransform r, string s, float size, Color c, TextAlignmentOptions al = TextAlignmentOptions.TopLeft, bool title = false)
        {
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = title ? Style.Title : Style.Body; t.fontSize = size; t.color = c; t.alignment = al; t.text = s;
            t.richText = true; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }
        static Button Btn(Transform parent, string label, float w, System.Action onClick)
        {
            var r = Rect("btn", parent); r.sizeDelta = new Vector2(w, 30);
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = 30;
            Img(r, new Color(0, 0, 0, .45f), Style.Slot);
            var b = r.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => onClick());
            Txt(Place(Rect("t", r), Vector2.zero, Vector2.one, new Vector2(6, 0), new Vector2(-6, 0)), label, 16, Style.Ink, TextAlignmentOptions.Center);
            return b;
        }
        static void SetBtn(Button b, bool on)
        {
            b.GetComponent<Image>().color = on ? new Color(.55f, .4f, .15f, .8f) : new Color(0, 0, 0, .45f);
        }

        public static GameObject Create()
        {
            Style.Load();
            // Jotunn's GUI canvas scales with the game's UI scale setting; its wood panel is the game's own look
            var gm = Jotunn.Managers.GUIManager.Instance;
            var front = Jotunn.Managers.GUIManager.CustomGUIFront;
            GameObject root; RectTransform win;
            if (front && gm != null)
            {
                root = gm.CreateWoodpanel(front.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, W, H);
                root.name = "UnlockTree"; win = (RectTransform)root.transform;
            }
            else
            {
                root = new GameObject("UnlockTree", typeof(RectTransform));
                Object.DontDestroyOnLoad(root);
                var canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
                var sc = root.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
                root.AddComponent<GraphicRaycaster>();
                win = Rect("window", root.transform); win.sizeDelta = new Vector2(W, H);
                Img(win, new Color(.11f, .095f, .08f, .97f));
            }

            // header
            _title = Txt(Place(Rect("title", win), new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -58), new Vector2(-24, -14)),
                         "Unlock Tree", 34, Style.Gold, TextAlignmentOptions.Left, true);
            _count = Txt(Place(Rect("count", win), new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -58), new Vector2(-64, -14)),
                         "", 18, Style.Ink, TextAlignmentOptions.Right);
            _backBtn = Btn(win, "←", 36, Back);
            Place(_backBtn.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-548, -52), new Vector2(-508, -20));
            UpdateBack();
            var x = Btn(win, "×", 32, SagaWindow.Close).GetComponent<RectTransform>();
            Place(x, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -50), new Vector2(-18, -18));

            // toolbar: theme pages + arrange
            var bar = Place(Rect("bar", win), new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -98), new Vector2(-24, -64));
            var hl = bar.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childForceExpandWidth = false; hl.childControlWidth = true; hl.childControlHeight = true;
            foreach (var th in Themes.All)
            {
                var k = th.key;
                _tabs[k] = Btn(bar, Text.L(th.en, th.fr), 150, () => { if (k == _theme) return; Remember(); _theme = k; Refresh(); });
            }
            var spacer = Rect("sp", bar); spacer.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _arrangeBtn = Btn(bar, Text.L("Arrange", "Disposer"), 120, () => { Arranging = !Arranging; Refresh(); });
            _resetBtn = Btn(bar, Text.L("Reset page", "Réinitialiser"), 140, () => { Layout.ResetTheme(_theme); Refresh(); });

            // tree viewport (scrolls / drags) on the left, details on the right
            var view = Place(Rect("view", win), Vector2.zero, Vector2.one, new Vector2(24, 44), new Vector2(-Side - 36, -106));
            Img(view, new Color(0, 0, 0, .35f));
            view.gameObject.AddComponent<RectMask2D>();
            _viewport = view;
            _content = Rect("content", view); _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0, 1);
            var sr = _scroll = view.gameObject.AddComponent<ScrollRect>(); sr.content = _content; sr.viewport = view;
            _content.localScale = Vector3.one * _zoom;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 0;   // the wheel zooms (Zoom); drag to pan sr.inertia = false;

            _detail = Place(Rect("detail", win), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-Side - 24, 44), new Vector2(-24, -106));
            Img(_detail, new Color(0, 0, 0, .35f));
            _detail.gameObject.AddComponent<RectMask2D>();
            var dc = Rect("dcontent", _detail); dc.anchorMin = new Vector2(0, 1); dc.anchorMax = new Vector2(1, 1); dc.pivot = new Vector2(.5f, 1);
            dc.offsetMin = new Vector2(14, 0); dc.offsetMax = new Vector2(-14, -12);
            _detailText = Txt(dc, "", 16, Style.Ink); _detailText.overflowMode = TextOverflowModes.Overflow;
            _detailText.raycastTarget = true; dc.gameObject.AddComponent<LinkClicks>();
            dc.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var dsr = _detail.gameObject.AddComponent<ScrollRect>(); dsr.content = dc; dsr.viewport = _detail; dsr.horizontal = false;
            dsr.movementType = ScrollRect.MovementType.Clamped; dsr.scrollSensitivity = 30;

            _win = win; Grip(win); ApplyScale();
            _foot = Txt(Place(Rect("foot", win), new Vector2(0, 0), new Vector2(1, 0), new Vector2(24, 10), new Vector2(-24, 38)), "", 13, Style.Dim, TextAlignmentOptions.Left);
            CreateSearch(win, gm);
            return root;
        }

        // ---------- content ----------
        public static void Refresh()
        {
            _tree = Provider.Current;
            if (_themesFor != _tree) { _themes = _tree.Nodes.Values.Where(n => n.Reachable).ToDictionary(n => n.Id, n => Themes.Of(_tree, n)); _themesFor = _tree; }
            _prog = Progress.Compute(_tree);
            BuildView();
            foreach (var th in Themes.All)
            {
                var b = _tabs[th.key]; SetBtn(b, th.key == _theme);
                int d = _themes.Count(kv => kv.Value.Contains(th.key) && _prog.IsDone(kv.Key)), tot = _themes.Count(kv => kv.Value.Contains(th.key));
                b.GetComponentInChildren<TMP_Text>().text = $"{Text.L(th.en, th.fr)} <size=12><color=#{Hex(Style.Dim)}>{d}/{tot}</color></size>";
            }
            if (!Plugin.DevMode.Value) Arranging = false;
            _arrangeBtn.gameObject.SetActive(Plugin.DevMode.Value);
            SetBtn(_arrangeBtn, Arranging); _resetBtn.gameObject.SetActive(Arranging);
            _count.text = $"{_prog.DoneCount} / {_prog.Total}";
            int avail = _themes.Count(kv => kv.Value.Contains(_theme) && _prog.Of(kv.Key) == State.Available);
            _foot.text = Arranging
                ? Text.L("Arrange (dev): every node is shown; drag them into place. Saved to BepInEx/config/unlocktree.layout.json, shipped by deploy.sh.",
                         "Disposer (dev) : tout est affiché ; glisse les éléments. Enregistré dans BepInEx/config/unlocktree.layout.json, intégré par deploy.sh.")
                : _tree.Source == "failed"
                ? Text.L("The tree could not be built: see the BepInEx log (Unlock Tree).", "L'arbre n'a pas pu être construit : voir le log BepInEx (Unlock Tree).")
                : Text.L($"{avail} available on this page · {_view.Done}/{_view.Total} done",
                         $"{avail} disponibles sur cette page · {_view.Done}/{_view.Total} faits");
            // a step folded into a group isn't on the page itself: its group's popup holds it (BuildView opened it)
            if (_selected == null || !(_view.Shown.Contains(_selected) || _view.GroupOf.ContainsKey(_selected)))
                _selected = Nearest(_selected)
                            ?? _view.Shown.Where(id => !IsGroup(id) && _prog.Of(id) == State.Available).OrderBy(id => _tree.Nodes[id].Depth).FirstOrDefault()
                            ?? _view.Roots.FirstOrDefault();
            Draw(!Arranging);
            ShowDetail(_selected);
        }

        // The step of this page closest to `from` (the selection on the page we come from): same biome, discovered,
        // nearest in depth; so switching tabs keeps you in the same part of the game instead of going back to Meadows.
        static string Nearest(string from)
        {
            var f = from == null ? null : _tree.Get(from);
            if (f == null && from != null && from.StartsWith("group:"))
            {
                // a group of the previous page: its parent is in the id ("group:<parent>|<key>")
                var pa = from.Substring(6).Split('|')[0];
                f = _tree.Get(pa);
            }
            if (f == null || !f.Reachable) return null;
            var cands = _view.Shown.Concat(_view.GroupOf.Keys).Where(id => !IsGroup(id) && _tree.Get(id) is Node n && n.Reachable && _prog.Of(id) != State.Locked);
            return cands.OrderBy(id => _tree.Nodes[id].Era == f.Era ? 0 : 1)
                        .ThenBy(id => Mathf.Abs(_tree.Nodes[id].Era - f.Era))
                        .ThenBy(id => _prog.Of(id) == State.Available ? 0 : 1)
                        .ThenBy(id => Mathf.Abs(_tree.Nodes[id].Depth.Bosses - f.Depth.Bosses)).ThenBy(id => Mathf.Abs(_tree.Nodes[id].Depth.Steps - f.Depth.Steps))
                        .FirstOrDefault();
        }

        /// Select a node from the detail panel: stay on this page if it's here, otherwise go to a page that has it.
        public static void Jump(string id)
        {
            if (IsGroup(id)) { if (id != _selected) Remember(); _selected = id; MarkSelected(); ShowDetail(id); return; }
            if (_tree.Get(id) == null || !_themes.TryGetValue(id, out var ths)) return;
            if (id != _selected) Remember();
            if (!ths.Contains(_theme)) _theme = Themes.All.Select(t => t.key).First(k => k != Themes.Everything && ths.Contains(k));
            _selected = id;
            Refresh();
        }
    }
}
