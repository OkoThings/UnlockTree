using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    // The right panel: a step's ways, amounts, unlocks; a group's members.
    static partial class Ui
    {
        // not discovered yet: shown as "?" to players; the dev sees everything while arranging
        static bool Unknown(string id) => !Arranging && St(id) == State.Locked;
        static string Name(string id) => Unknown(id) ? "?" : IsGroup(id) ? GroupName(id) : Text.Name(_tree, id);
        static string Link(string id, string text) => $"<link=\"{id}\"><u>{text}</u></link>";

        // ---------- details ----------
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static void ShowDetail(string id)
        {
            if (IsGroup(id)) { GroupDetail(id); return; }
            var n = _tree.Get(id);
            if (n == null) { _detailText.text = ""; return; }
            var sb = new StringBuilder(); var st = _prog.Of(id);
            if (Unknown(id))
            {
                // like Minecraft: no spoilers, only which known steps lead there
                sb.Append($"<size=24><b>?</b></size>\n<color=#{Hex(Style.Dim)}>{Text.L("Not discovered yet", "Pas encore découvert")}</color>\n\n");
                sb.Append($"<b>{Text.L("Comes after", "Vient après")}</b>\n");
                foreach (var r in (n.Best?.Req ?? new List<string>()).Distinct())
                    sb.Append($"   <color=#{Hex(_prog.IsDone(r) ? Style.Gold : Style.Dim)}>{(_prog.IsDone(r) ? "✓" : "✗")} {Link(r, Name(r))}</color>\n");
                _detailText.text = sb.ToString();
                return;
            }
            sb.Append($"<size=24><b>{Text.Name(_tree, id)}</b></size>\n");
            var stTxt = _prog.Implied.Contains(id) ? Text.L("Done in the world", "Fait dans le monde")
                : st == State.Done ? Text.L("Done", "Fait") : st == State.Available ? Text.L("Available", "Disponible") : Text.L("Locked", "Verrouillé");
            sb.Append($"<color=#{Hex(st == State.Done ? Style.Gold : st == State.Available ? Style.Steel : Style.Dim)}>{stTxt}</color>\n");
            if (n.Reachable)
                sb.Append($"<color=#{Hex(n.ImpTier >= 4 ? Style.Gold : Style.Dim)}>{Text.Importance(n)}</color> <size=12><color=#{Hex(Style.Dim)}>({Text.L($"usefulness #{n.ImpRank} of {_tree.ImpTotal}", $"utilité : n° {n.ImpRank} sur {_tree.ImpTotal}")})</color></size>\n");
            var desc = Text.Description(_tree, id);
            if (!string.IsNullOrEmpty(desc)) sb.Append($"<i><color=#{Hex(Style.Dim)}>{desc}</color></i>\n");
            var ways = n.Options.Where(o => o.Req.All(r => _tree.Get(r)?.Reachable == true))
                                .OrderBy(o => _prog.Done.Count > 0 && o.Req.All(_prog.IsDone) ? 0 : 1).ThenBy(o => o == n.Best ? 0 : 1).ToList();
            sb.Append($"\n<b>{(ways.Count == 1 ? Text.L("How to get it", "Comment l'obtenir") : Text.L($"{ways.Count} ways to get it", $"{ways.Count} façons de l'obtenir"))}</b>\n");
            foreach (var o in ways.Take(6))
            {
                bool ready = o.Req.All(_prog.IsDone);
                sb.Append($"<color=#{Hex(ready ? Style.Steel : Style.Ink)}>• {Text.Way(_tree, o)}</color>\n");
                var amounts = Text.Amounts(o);
                foreach (var r in o.Req)
                {
                    bool ok = _prog.IsDone(r);
                    sb.Append($"   <color=#{Hex(ok ? Style.Gold : Style.Dim)}>{(ok ? "✓" : "✗")} {Link(r, Name(r))}{(amounts.TryGetValue(r, out var a) ? " ×" + a : "")}</color>\n");
                }
            }
            if (ways.Count > 6) sb.Append($"<color=#{Hex(Style.Dim)}>{Text.L($"…and {ways.Count - 6} more", $"…et {ways.Count - 6} de plus")}</color>\n");
            var un = _tree.Unlocks.TryGetValue(id, out var u) ? u : new List<string>();
            sb.Append($"\n<b>{(un.Count == 0 ? Text.L("Nothing else needs this", "Rien d'autre n'en a besoin") : Text.L($"Unlocks {un.Count}", $"Débloque {un.Count}"))}</b>\n");
            foreach (var x in un.OrderByDescending(x => _tree.Nodes[x].Imp).Take(30))   // most useful first
                sb.Append($"<color=#{Hex(_prog.IsDone(x) ? Style.Gold : _prog.Of(x) == State.Available ? Style.Steel : Style.Dim)}>{Link(x, Name(x))}</color>   ");
            if (un.Count > 30) sb.Append(Text.L($"… +{un.Count - 30}", $"… +{un.Count - 30}"));
            _detailText.text = sb.ToString();
        }

        static void GroupDetail(string id)
        {
            var ms = _view.Groups[id]; var sb = new StringBuilder();
            int done = ms.Count(_prog.IsDone);
            sb.Append($"<size=24><b>{Name(id)}</b></size>\n");
            sb.Append($"<color=#{Hex(done == ms.Count ? Style.Gold : Style.Steel)}>{Text.L($"{done} of {ms.Count} done", $"{done} sur {ms.Count} faits")}</color>\n");
            sb.Append($"<i><color=#{Hex(Style.Dim)}>{(_popup == id ? Text.L("Click the tile again to close the group.", "Clique encore sur la case pour refermer le groupe.") : Text.L("Click the tile to open the group.", "Clique sur la case pour ouvrir le groupe."))}</color></i>\n\n");
            if (_view.Parent.TryGetValue(id, out var pa))
                sb.Append($"<b>{Text.L("Comes after", "Vient après")}</b>  {Link(pa, Name(pa))}\n\n");
            foreach (var (label, sel) in new (string, System.Func<string, bool>)[] {
                (Text.L("Available", "Disponibles"), m => _prog.Of(m) == State.Available),
                (Text.L("Done", "Faits"), m => _prog.IsDone(m)),
                (Text.L("Not discovered", "Pas découverts"), m => _prog.Of(m) == State.Locked) })
            {
                var part = ms.Where(sel).ToList(); if (part.Count == 0) continue;
                sb.Append($"<b>{label}</b> ({part.Count})\n");
                var c = _prog.Of(part[0]) == State.Done ? Style.Gold : _prog.Of(part[0]) == State.Available ? Style.Steel : Style.Dim;
                sb.Append($"<color=#{Hex(c)}>{string.Join("   ", part.Select(m => Link(m, Name(m))))}</color>\n\n");
            }
            _detailText.text = sb.ToString();
        }

        // clicking an underlined name in the detail panel selects that node
        class LinkClicks : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData e)
            {
                var t = GetComponent<TMP_Text>();
                int i = TMP_TextUtilities.FindIntersectingLink(t, e.position, e.pressEventCamera);
                if (i >= 0) Jump(t.textInfo.linkInfo[i].GetLinkID());
            }
        }
    }
}
