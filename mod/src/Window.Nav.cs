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
    
        // ---------- window size: drag the bottom-right corner, double-click it to reset; kept in the config ----------
        static RectTransform _win;
        static float WinScale => _win ? _win.localScale.x : 1;
        public static void ApplyScale()
        {
            if (!_win) return;
            var s = Plugin.WindowScale.Value;
            var room = _win.parent is RectTransform p ? p.rect.size : new Vector2(W, H);
            if (room.x > 0 && room.y > 0) s = Mathf.Min(s, room.x / W, room.y / H);   // never larger than the screen
            _win.localScale = Vector3.one * Mathf.Max(.5f, s);
            if (_content) Rethicken();
        }
        static void Grip(RectTransform win)
        {
            var g = Place(Rect("grip", win), Vector2.right, Vector2.right, new Vector2(-30, 6), new Vector2(-6, 30));
            Img(g, new Color(0, 0, 0, 0));                                       // catches the mouse
            for (int i = 1; i <= 3; i++)                                         // three diagonal strokes, like a window corner
            {
                float k = 7 * i;                                                 // stroke from (-k, 0) to (0, k), corner-relative
                var bar = Rect("stroke", g); bar.anchorMin = bar.anchorMax = Vector2.right; bar.pivot = new Vector2(.5f, .5f);
                bar.anchoredPosition = new Vector2(-3 - k / 2, 3 + k / 2); bar.sizeDelta = new Vector2(k * 1.414f, 2);
                bar.localRotation = Quaternion.Euler(0, 0, 45);
                Img(bar, Style.Dim).raycastTarget = false;
            }
            g.gameObject.AddComponent<Resizer>();
        }
        class Resizer : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
        {
            float _s0, _d0; Vector2 _c;
            public void OnBeginDrag(PointerEventData e)
            {
                _c = RectTransformUtility.WorldToScreenPoint(e.pressEventCamera, _win.position);   // the window is centred
                _d0 = Mathf.Max(1, (e.position - _c).magnitude); _s0 = WinScale;
            }
            public void OnDrag(PointerEventData e)
            {
                // set the scale directly while dragging (smooth); the config is written once, at the end
                _win.localScale = Vector3.one * Mathf.Clamp(_s0 * (e.position - _c).magnitude / _d0, .5f, 2.5f);
                Rethicken();
            }
            public void OnEndDrag(PointerEventData e) => Plugin.WindowScale.Value = Mathf.Round(WinScale * 100) / 100;
            public void OnPointerClick(PointerEventData e) { if (e.clickCount == 2) Plugin.WindowScale.Value = 1; }
        }
}
}
