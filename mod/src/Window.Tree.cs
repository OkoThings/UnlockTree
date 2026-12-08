using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    // The page: tiles, wires, leaf boxes, the open group's floating panel, dev arrange.
    static partial class Ui
    {
        // ---------- groups ----------
        static bool IsGroup(string id) => _view != null && id != null && _view.Groups.ContainsKey(id);
        // a group is done when all its members are, available when one of them is reachable
        static State St(string id)
        {
            if (!IsGroup(id)) return _prog.Of(id);
            var ms = _view.Groups[id];
            return ms.All(_prog.IsDone) ? State.Done : ms.Any(m => _prog.Of(m) != State.Locked) ? State.Available : State.Locked;
        }
        static bool IsDone(string id) => IsGroup(id) ? _view.Groups[id].All(_prog.IsDone) : _prog.IsDone(id);
        static string GroupName(string id) =>
            Groups.Name(_tree, _view.GroupKey[id], _view.Groups[id].Where(m => _prog.Of(m) != State.Locked));
        static void BuildView()
        {
            _view = View.Build(_tree, _prog.IsDone, _theme, _themes);
            // the selected step is inside a group (search, link, back): open that group; else keep the open one
            // only while it still exists on this page
            if (_selected != null && _view.GroupOf.TryGetValue(_selected, out var g)) _popup = g;
            else if (_popup != null && !_view.Groups.ContainsKey(_popup)) _popup = null;
        }
        static void ToggleGroup(string id)
        {
            var was = _popup;
            _popup = _popup == id ? null : id;
            if (id != _selected) Remember();
            _selected = id;
            ClosePopup(was);
            if (_popup != null && _pos.TryGetValue(_popup, out var gp)) Popup(_popup, At(gp));
            if (_popup != null && _marks.TryGetValue(_popup, out var m) && m) m.text = "−";
            MarkSelected(); ShowDetail(id);
        }

        static void ClosePopup(string gid)
        {
            if (_popupGo) Object.Destroy(_popupGo);
            _popupGo = null;
            if (gid != null && _marks.TryGetValue(gid, out var m) && m) m.text = "+";
        }
        // the white highlight over the selected tile, wherever that tile is (tree or open group)
        static void MarkSelected()
        {
            if (_selMark) Object.Destroy(_selMark);
            _selMark = null;
            if (_selected == null || !_widgets.TryGetValue(_selected, out var r) || !r) return;
            var sel = Place(Rect("sel", r), Vector2.zero, Vector2.one, new Vector2(-4, -4), new Vector2(4, 4));
            Img(sel, new Color(1, 1, 1, .18f)).raycastTarget = false;
            _selMark = sel.gameObject;
        }

        // icon centre of a cell: high in the cell so the two-line label underneath has room
        const float IconY = 42;
        static Vector2 At((float c, float r) p) => new Vector2(p.c * Layout.CW + Layout.CW / 2 + 10, -(p.r * Layout.CH + IconY + 8));

        static void Draw(bool scrollToFrontier = false)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = _content.childCount - 1; i >= 0; i--) Object.Destroy(_content.GetChild(i).gameObject);
            _widgets.Clear(); _marks.Clear(); _segs.Clear(); _fills.Clear(); _selMark = _popupGo = null;
            _pos = Layout.Place(_view, _tree);
            float maxC = _pos.Values.Select(p => p.c).DefaultIfEmpty(0).Max(), maxR = _pos.Values.Select(p => p.r).DefaultIfEmpty(0).Max();
            _content.sizeDelta = new Vector2((maxC + 1) * Layout.CW + 20, (maxR + 1) * Layout.CH + 24);
            var edges = Rect("edges", _content); edges.anchorMin = edges.anchorMax = edges.pivot = new Vector2(0, 1);
            var boxed = new HashSet<string>();
            foreach (var bl in Layout.Blocks)
            {
                if (!_pos.TryGetValue(bl.From, out var fp)) continue;
                boxed.UnionWith(bl.Ids);
                var tl = At((bl.C, bl.R)) + new Vector2(-Layout.CW / 2 + 4, IconY - 4);
                var box = Rect("block:" + bl.From, edges); box.anchorMin = box.anchorMax = new Vector2(0, 1); box.pivot = new Vector2(0, 1);
                box.anchoredPosition = tl; box.sizeDelta = new Vector2(bl.Cols * Layout.CW - 8, bl.Rows * Layout.CH - 8);
                var done = bl.Ids.All(IsDone);
                Img(box, done ? new Color(.85f, .65f, .3f, .55f) : new Color(.6f, .6f, .6f, .35f)).raycastTarget = false;          // rim
                var bf = Place(Rect("fill", box), Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
                Img(bf, new Color(.05f, .04f, .03f, .6f)).raycastTarget = false; _fills.Add(bf);
                var st = bl.Ids.All(IsDone) ? State.Done : IsDone(bl.From) || (IsGroup(bl.From) && St(bl.From) != State.Locked) ? State.Available : State.Locked;
                // the wire ends on the box's left border, half a cell before a normal child, so bend it just before the
                // border (in the gap after the parent's label) rather than halfway, which would cut through the label
                var boxLeft = At((bl.C, bl.R)) - new Vector2(Layout.CW / 2 - 4, 0);
                Edge(edges, At(fp), boxLeft, st, boxLeft.x - 4);
            }
            foreach (var kv in _view.Parent)
                if (!boxed.Contains(kv.Key) && _pos.TryGetValue(kv.Key, out var c) && _pos.TryGetValue(kv.Value, out var p)) Edge(edges, At(p), At(c), St(kv.Key));
            foreach (var kv in _pos) NodeWidget(kv.Key, At(kv.Value));
            if (_popup != null && _pos.TryGetValue(_popup, out var gp)) Popup(_popup, At(gp));
            MarkSelected(); Rethicken();
            if (Plugin.DevMode.Value) Plugin.Log.LogInfo($"Draw {_theme}: {_pos.Count} tiles in {sw.ElapsedMilliseconds} ms");
            var target = _selected != null && _view.GroupOf.TryGetValue(_selected, out var sg) ? sg : _selected;   // a member: scroll to its group
            if (scrollToFrontier && target != null && _pos.TryGetValue(target, out var sp))
            {
                // bring the selected (first available) node into view, a little left of centre
                var at = At(sp) * _zoom; var vs = _viewport.rect.size; var cs = _content.sizeDelta * _zoom;
                float x = Mathf.Clamp(at.x - vs.x * .35f, 0, Mathf.Max(0, cs.x - vs.x));
                float y = Mathf.Clamp(-at.y - vs.y * .5f, 0, Mathf.Max(0, cs.y - vs.y));
                _content.anchoredPosition = new Vector2(-x, y);
            }
        }

        // the open group's members, in a panel floating next to its tile (drawn last: above everything)
        static void Popup(string gid, Vector2 at)
        {
            var ms = _view.Groups[gid].OrderBy(m => _prog.IsDone(m) ? 1 : _prog.Of(m) == State.Available ? 0 : 2)
                                      .ThenBy(m => _tree.Nodes[m].Depth).ToList();
            var (rows, cols) = Grid.Popup(ms.Count);
            float w = cols * Layout.CW + 16, h = rows * Layout.CH + 16;
            // to the right of the tile, or to its left if it would run off the page; top level with the tile
            var x = at.x + 40; if (x + w > _content.sizeDelta.x && at.x - 40 - w > 0) x = at.x - 40 - w;
            var y = at.y + 40;                                                  // y goes down (negative)
            if (y - h < -_content.sizeDelta.y) y = Mathf.Min(0, -_content.sizeDelta.y + h);   // keep it on the page
            if (y - h < -_content.sizeDelta.y) _content.sizeDelta = new Vector2(_content.sizeDelta.x, h - y);   // page shorter than the panel
            if (x + w > _content.sizeDelta.x) _content.sizeDelta = new Vector2(x + w + 8, _content.sizeDelta.y);
            var p = Rect("popup", _content); p.anchorMin = p.anchorMax = p.pivot = new Vector2(0, 1);
            p.anchoredPosition = new Vector2(x, y); p.sizeDelta = new Vector2(w, h); _popupGo = p.gameObject;
            Img(p, new Color(Style.Gold.r, Style.Gold.g, Style.Gold.b, .8f));                       // rim; blocks clicks to the tree below
            var pf = Place(Rect("fill", p), Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            Img(pf, new Color(.07f, .055f, .04f, .97f)).raycastTarget = false; _fills.Add(pf); Inset(pf, Mathf.Max(2, 1.4f / PixelScale()));
            for (int i = 0; i < ms.Count; i++)
                NodeWidget(ms[i], new Vector2(8 + (i % cols) * Layout.CW + Layout.CW / 2, -(8 + (i / cols) * Layout.CH + IconY)), p);
        }

        // Wires and box rims are a few units thick: zoomed far out they'd fall under a pixel and shimmer as the view
        // moves. Keep them at least ~1.5 screen pixels wide, whatever the zoom and the game's UI scale.
        static readonly List<(RectTransform r, Vector2 p, Vector2 q)> _segs = new List<(RectTransform, Vector2, Vector2)>();
        static readonly List<RectTransform> _fills = new List<RectTransform>();
        static float PixelScale()
        {
            var c = _content ? _content.GetComponentInParent<Canvas>() : null;
            return (c ? c.rootCanvas.scaleFactor : 1) * WinScale * _zoom;
        }
        static float LineWidth() => Mathf.Max(3, 1.6f / PixelScale());
        static void Thicken(RectTransform r, Vector2 p, Vector2 q, float w)
        {
            float x0 = Mathf.Min(p.x, q.x), x1 = Mathf.Max(p.x, q.x), y0 = Mathf.Max(p.y, q.y), y1 = Mathf.Min(p.y, q.y);
            r.anchoredPosition = new Vector2(x0 - w / 2, y0 + w / 2); r.sizeDelta = new Vector2(x1 - x0 + w, y0 - y1 + w);
        }
        static void Inset(RectTransform fill, float rim) { fill.offsetMin = new Vector2(rim, rim); fill.offsetMax = new Vector2(-rim, -rim); }
        static void Rethicken()
        {
            float w = LineWidth(), rim = Mathf.Max(2, 1.4f / PixelScale());
            foreach (var (r, p, q) in _segs) if (r) Thicken(r, p, q, w);
            foreach (var f in _fills) if (f) Inset(f, rim);
        }

        static void Edge(RectTransform parent, Vector2 a, Vector2 b, State st, float? bendX = null)
        {
            var col = st == State.Done ? new Color(Style.Gold.r, Style.Gold.g, Style.Gold.b, .7f) : st == State.Available ? new Color(Style.Steel.r, Style.Steel.g, Style.Steel.b, .6f) : new Color(.35f, .35f, .35f, .7f);
            float mx = bendX ?? (a.x + b.x) / 2;
            void Seg(Vector2 p, Vector2 q)
            {
                var r = Rect("e", parent); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
                Img(r, col).raycastTarget = false;
                _segs.Add((r, p, q)); Thicken(r, p, q, LineWidth());
            }
            Seg(a, new Vector2(mx, a.y)); Seg(new Vector2(mx, a.y), new Vector2(mx, b.y)); Seg(new Vector2(mx, b.y), b);
        }

        static void NodeWidget(string id, Vector2 at, RectTransform parent = null)
        {
            parent = parent ?? _content; bool inPopup = parent != _content;
            bool grp = IsGroup(id);
            var n = grp ? null : _tree.Get(id); var st = St(id);
            var col = st == State.Done ? new Color(.9f, .7f, .3f, 1) : st == State.Available ? new Color(.75f, .85f, .95f, 1) : new Color(.45f, .45f, .45f, .9f);
            if (grp)
            {
                // two cards behind the tile: it reads as a pile of steps
                for (int k = 2; k >= 1; k--)
                {
                    var back = Rect("stack", parent); back.anchorMin = back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(.5f, .5f);
                    back.anchoredPosition = at + new Vector2(5 * k, 5 * k); back.sizeDelta = new Vector2(60, 60);
                    Img(back, new Color(col.r * .6f, col.g * .6f, col.b * .6f, .9f), Style.Slot).raycastTarget = false;
                }
            }
            var r = Rect(id, parent); r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = at; r.sizeDelta = new Vector2(60, 60); _widgets[id] = r;
            var frame = Img(r, col, Style.Slot);
            if (!Style.Slot) frame.color = st == State.Done ? new Color(.45f, .35f, .15f) : st == State.Available ? new Color(.2f, .27f, .33f) : new Color(.15f, .15f, .15f);
            Sprite icon = null;
            if (grp && !Unknown(id))
            {
                var ms = _view.Groups[id];
                var face = ms.FirstOrDefault(_prog.IsDone) ?? ms.FirstOrDefault(m => _prog.Of(m) == State.Available);
                icon = face != null ? Icons.For(_tree, _tree.Get(face)) : null;
            }
            else if (!grp && !Unknown(id)) icon = Icons.For(_tree, n);
            var ir = Place(Rect("icon", r), Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            if (Unknown(id)) Txt(ir, "?", 30, Style.Dim, TextAlignmentOptions.Center, true);
            else if (icon) { var ii = Img(ir, st == State.Locked ? new Color(0, 0, 0, .85f) : Color.white); ii.sprite = icon; ii.type = Image.Type.Simple; ii.preserveAspect = true; ii.raycastTarget = false; }
            else Txt(ir, grp ? "…" : Glyph(n), 26, st == State.Locked ? Style.Dim : Style.Gold, TextAlignmentOptions.Center, true);
            if (!grp && _prog.Implied.Contains(id)) frame.color = new Color(.7f, .6f, .4f, .8f);
            if (grp)
            {
                // count badge (done / members) in the top right corner, and an open/closed marker
                var ms = _view.Groups[id];
                var badge = Place(Rect("count", r), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -16), new Vector2(14, 6));
                Img(badge, new Color(0, 0, 0, .8f), Style.Slot).raycastTarget = false;
                // an Image and a text can't share a GameObject (one Graphic each): the text goes on a child
                Txt(Place(Rect("n", badge), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), $"{ms.Count(_prog.IsDone)}/{ms.Count}", 12, st == State.Done ? Style.Gold : Style.Ink, TextAlignmentOptions.Center).textWrappingMode = TextWrappingModes.NoWrap;
                var mark = Place(Rect("open", r), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 2), new Vector2(14, 20));
                _marks[id] = Txt(mark, _popup == id ? "−" : "+", 18, Style.Gold, TextAlignmentOptions.Center, true);
            }
            var lab = Place(Rect("label", r), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-(Layout.CW / 2 - 4), -38), new Vector2(Layout.CW / 2 - 4, -3));
            var lt = Txt(lab, Unknown(id) ? "" : grp ? GroupName(id) : Text.Name(_tree, id), 13, st == State.Locked ? Style.Dim : st == State.Done ? Style.Gold : Style.Ink, TextAlignmentOptions.Top);
            lt.fontSize = 13; lt.enableAutoSizing = true; lt.fontSizeMin = 10; lt.fontSizeMax = 13; lt.lineSpacing = -12;
            if (n != null && (n.Kind == "biome" || n.Kind == "boss")) r.localScale = Vector3.one * 1.15f;
            var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.ColorTint;
            b.onClick.AddListener(() =>
            {
                if (Arranging) return;
                if (grp) { ToggleGroup(id); return; }
                if (!inPopup && _popup != null) { ClosePopup(_popup); _popup = null; }   // clicking elsewhere in the tree closes the open group
                if (id != _selected) Remember();
                _selected = id; MarkSelected(); ShowDetail(id);
            });
            if (Arranging && !inPopup) r.gameObject.AddComponent<Dragger>().Id = id;
        }

        static string Glyph(Node n) => n.Kind == "biome" ? "◈" : n.Kind == "tool" ? "⚒" : n.Kind == "gate" ? "⛩" : n.Kind == "boss" ? "☠" : "?";

        // ---------- hand layout ----------
        // Dev arrange: dragging a node moves it with its whole branch; dragging a node of a grid moves the grid.
        class Dragger : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public string Id; Vector2 _grab; string _key;
            List<(RectTransform rt, Vector2 start)> _moving;
            public void OnBeginDrag(PointerEventData e)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_content, e.position, e.pressEventCamera, out _grab);
                var block = Layout.Blocks.FirstOrDefault(b => b.Ids.Contains(Id));
                IEnumerable<string> ids;
                if (block != null) { _key = Layout.BlockKey(block.From); ids = block.Ids.SelectMany(Branch); }
                else { _key = Id; ids = Branch(Id); }
                var set = new HashSet<string>(ids);
                _moving = new List<(RectTransform, Vector2)>();
                foreach (Transform t in _content)
                    if (set.Contains(t.name) || (t.name == "block:" + (block?.From ?? "-"))) _moving.Add(((RectTransform)t, ((RectTransform)t).anchoredPosition));
                foreach (Transform t in _content.Find("edges"))
                    if (t.name == "block:" + (block?.From ?? "-") || set.Any(x => t.name == "block:" + x)) _moving.Add(((RectTransform)t, ((RectTransform)t).anchoredPosition));
                foreach (var (rt, _) in _moving) rt.SetAsLastSibling();
            }
            static IEnumerable<string> Branch(string id)
            {
                yield return id;
                if (_view.Kids.TryGetValue(id, out var ks)) foreach (var k in ks) foreach (var x in Branch(k)) yield return x;
            }
            public void OnDrag(PointerEventData e)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_content, e.position, e.pressEventCamera, out var p);
                foreach (var (rt, start) in _moving) rt.anchoredPosition = start + (p - _grab);
            }
            public void OnEndDrag(PointerEventData e)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_content, e.position, e.pressEventCamera, out var p);
                var d = p - _grab;
                float dc = Mathf.Round(d.x / Layout.CW * 2) / 2, dr = Mathf.Round(-d.y / Layout.CH * 2) / 2;   // half-cell steps
                if (dc != 0 || dr != 0) Layout.Move(_theme, _key, dc, dr);
                Draw();
            }
        }
    }
}
