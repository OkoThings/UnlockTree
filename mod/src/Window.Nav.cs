using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    // Moving around: back history, mouse-wheel zoom, clicks outside an open group.
    static partial class Ui
    {
        // ---------- back ----------
        // Browser-like history of where the player was (page, selected step, scroll). Every page change, jump and
        // click on a step is a step back; right click, the mouse's back button or the ← button go back.
        static readonly List<(string theme, string sel, Vector2 scroll)> _history = new List<(string, string, Vector2)>();
        static Button _backBtn;
        static void Remember()
        {
            if (!_content) return;
            _history.Add((_theme, _selected, _content.anchoredPosition));
            if (_history.Count > 50) _history.RemoveAt(0);
            UpdateBack();
        }
        // ---------- zoom: mouse wheel (drag to pan), around the point under the mouse ----------
        static ScrollRect _scroll; static float _zoom = 1;
        const float ZoomMin = .2f, ZoomMax = 1.5f;
        // A click (not a drag) anywhere on the tree outside the open group's panel and its tile closes the group.
        static Vector2 _downAt; static bool _downOk;
        public static void ClickAway()
        {
            if (Input.GetMouseButtonDown(0)) { _downAt = Input.mousePosition; _downOk = _popup != null; }
            if (!Input.GetMouseButtonUp(0) || !_downOk) return;
            _downOk = false;
            if (_popup == null || !_viewport || ((Vector2)Input.mousePosition - _downAt).magnitude > 6) return;
            Vector2 m = Input.mousePosition;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_viewport, m, null)) return;
            if (_popupGo && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_popupGo.transform, m, null)) return;
            if (_widgets.TryGetValue(_popup, out var tile) && tile && RectTransformUtility.RectangleContainsScreenPoint(tile, m, null)) return;
            var was = _popup; ClosePopup(_popup); _popup = null;
            if (_selected == was) ShowDetail(was);   // its "click again to close" hint
        }

        public static void Zoom()
        {
            if (!_scroll || !_viewport) return;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel == 0) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_viewport, Input.mousePosition, null)) return;
            float z = Mathf.Clamp(_zoom * Mathf.Pow(1.12f, wheel), ZoomMin, ZoomMax);
            if (Mathf.Approximately(z, _zoom)) return;
            // keep the content point under the mouse where it is: view = anchored + local * zoom
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_content, Input.mousePosition, null, out var local);
            var view = _content.anchoredPosition + local * _zoom;
            _zoom = z; _content.localScale = Vector3.one * z; Rethicken();
            var pos = view - local * z;
            // clamp like the scroll rect: content (scaled) stays over the viewport
            var vs = _viewport.rect.size; var cs = _content.sizeDelta * z;
            pos.x = Mathf.Clamp(pos.x, Mathf.Min(0, vs.x - cs.x), 0);
            pos.y = Mathf.Clamp(pos.y, 0, Mathf.Max(0, cs.y - vs.y));
            _content.anchoredPosition = pos;
        }

        static void UpdateBack() { if (_backBtn) _backBtn.GetComponentInChildren<TMP_Text>().color = _history.Count > 0 ? Style.Ink : Style.Dim; }
        public static void Back()
        {
            if (_history.Count == 0) return;
            var (theme, sel, scroll) = _history[_history.Count - 1]; _history.RemoveAt(_history.Count - 1);
            _theme = theme; _selected = sel;
            Refresh();
            _content.anchoredPosition = scroll;
            UpdateBack();
        }
    }
}
