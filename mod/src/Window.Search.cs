using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    // The search box and its drop-down.
    static partial class Ui
    {
        // ---------- search ----------
        // A box in the header; matches drop down under it, across every page. Picking one jumps to it.
        // Undiscovered nodes never match (same no-spoiler rule as the "?" in the tree).
        static InputField _search; static RectTransform _results;
        const int MaxResults = 10;
        public static bool Typing => _search && _search.isFocused;

        static void CreateSearch(RectTransform win, Jotunn.Managers.GUIManager gm)
        {
            if (gm == null) return;
            var go = gm.CreateInputField(win, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-340, -36), InputField.ContentType.Standard,
                                         Text.L("Search…", "Rechercher…"), 16, 300, 32);
            _search = go.GetComponent<InputField>();
            _search.onValueChanged.AddListener(_ => ShowResults());
            _search.onEndEdit.AddListener(_ =>
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { var f = Search(_search.text).FirstOrDefault(); if (f != null) Pick(f); }
            });
            _results = Rect("results", win);
            _results.anchorMin = _results.anchorMax = new Vector2(1, 1); _results.pivot = new Vector2(.5f, 1);
            _results.anchoredPosition = new Vector2(-340, -54);
            Img(_results, new Color(.08f, .07f, .06f, .97f), Style.Slot);
            var vl = _results.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(4, 4, 4, 4); vl.spacing = 2; vl.childControlWidth = vl.childControlHeight = true; vl.childForceExpandHeight = false;
            var fit = _results.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _results.sizeDelta = new Vector2(360, 0);
            _results.gameObject.SetActive(false);
        }

        /// Escape while searching clears the box instead of closing the window.
        /// The InputField may handle Escape itself (drop focus) before our Update runs, so focus is also judged
        /// from the previous frame (WasTyping, set in Plugin.LateUpdate).
        public static bool WasTyping;
        public static bool ConsumeEscape()
        {
            if (_popup != null && (_search == null || string.IsNullOrEmpty(_search.text))) { ClosePopup(_popup); _popup = null; return true; }
            if (!_search || (string.IsNullOrEmpty(_search.text) && !_search.isFocused && !WasTyping)) return false;
            ClearSearch();
            return true;
        }

        public static void ClearSearch()
        {
            if (!_search) return;
            _search.text = "";
            _search.DeactivateInputField();
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject == _search.gameObject) EventSystem.current.SetSelectedGameObject(null);
            if (_results) _results.gameObject.SetActive(false);
        }

        // lower case, no accents, no rich text: "Épée" matches "epee"
        static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "").Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }

        static List<string> Search(string query)
        {
            var q = Fold(query).Trim();
            if (q.Length == 0 || _tree == null || _themes == null) return new List<string>();
            int Score(string id)
            {
                var name = Fold(Text.Name(_tree, id));
                if (name.StartsWith(q)) return 0;
                if (name.Contains(" " + q)) return 1;
                if (name.Contains(q)) return 2;
                var n = _tree.Nodes[id];   // the other language's name, or the prefab id
                return Fold(n.En).Contains(q) || Fold(n.Fr).Contains(q) || Fold(id).Contains(q) ? 3 : -1;
            }
            return _themes.Keys.Where(id => !Unknown(id))
                .Select(id => (id, s: Score(id))).Where(x => x.s >= 0)
                .OrderBy(x => x.s).ThenBy(x => _prog.Of(x.id) == State.Available ? 0 : 1).ThenBy(x => _tree.Nodes[x.id].Depth).ThenBy(x => Text.Name(_tree, x.id))
                .Select(x => x.id).ToList();
        }

        static void ShowResults()
        {
            for (int i = _results.childCount - 1; i >= 0; i--) Object.Destroy(_results.GetChild(i).gameObject);
            if (string.IsNullOrWhiteSpace(_search.text)) { _results.gameObject.SetActive(false); return; }
            var hits = Search(_search.text);
            _results.gameObject.SetActive(true); _results.SetAsLastSibling();
            if (hits.Count == 0)
            {
                var r = Rect("none", _results); r.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
                Txt(Place(Rect("t", r), Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0)), Text.L("No match among discovered steps", "Aucun résultat parmi les étapes découvertes"),
                    14, Style.Dim, TextAlignmentOptions.MidlineLeft);
                return;
            }
            foreach (var id in hits.Take(MaxResults)) ResultRow(id);
            if (hits.Count > MaxResults)
            {
                var r = Rect("more", _results); r.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
                Txt(Place(Rect("t", r), Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0)), Text.L($"…{hits.Count - MaxResults} more, keep typing", $"…{hits.Count - MaxResults} de plus, précise"),
                    13, Style.Dim, TextAlignmentOptions.MidlineLeft);
            }
        }

        static void ResultRow(string id)
        {
            var n = _tree.Get(id); var st = _prog.Of(id);
            var r = Rect("hit:" + id, _results); r.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            Img(r, new Color(0, 0, 0, .35f));
            var icon = Icons.For(_tree, n);
            var ir = Place(Rect("icon", r), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(4, -14), new Vector2(32, 14));
            if (icon) { var ii = Img(ir, Color.white); ii.sprite = icon; ii.type = Image.Type.Simple; ii.preserveAspect = true; ii.raycastTarget = false; }
            else Txt(ir, Glyph(n), 20, Style.Gold, TextAlignmentOptions.Center, true);
            var pages = Themes.All.Where(t => t.key != Themes.Everything && _themes[id].Contains(t.key)).Select(t => Text.L(t.en, t.fr));
            var stTxt = st == State.Done ? Text.L("done", "fait") : Text.L("available", "disponible");
            Txt(Place(Rect("t", r), Vector2.zero, Vector2.one, new Vector2(40, 0), new Vector2(-8, 0)),
                $"{Text.Name(_tree, id)}  <size=12><color=#{Hex(Style.Dim)}>{stTxt} · {string.Join(", ", pages)}</color></size>",
                15, st == State.Done ? Style.Gold : Style.Steel, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
            var b = r.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => Pick(id));
        }

        static void Pick(string id)
        {
            ClearSearch();
            Jump(id);
        }
    }
}
