using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnlockTree
{
    /// The game side of Groups: sorting pieces by build-menu category and material, and the groups' names.
    public static partial class Groups
    {
        static Groups() { PieceSort = GamePieceSort; }
        static string GamePieceSort(string id)
        {
            var pc = ZNetScene.instance ? ZNetScene.instance.GetPrefab(id)?.GetComponent<Piece>() : null;
            if (!pc) return null;
            var main = pc.m_resources?.Where(r => r.m_resItem).OrderByDescending(r => r.m_amount).FirstOrDefault()?.m_resItem;
            int cat = (int)pc.m_category == 5 ? 2 : (int)pc.m_category;   // Deep North pieces (67° roofs...) are building pieces
            return "piece:" + cat + (main ? ":" + main.name : "");
        }

        // Piece.PieceCategory -> the game's own tab label. Fixed on purpose: reading the labels off the piece tables
        // mixed menus up (the Deep North pieces, category 5, have no tab of their own, so a feast table's
        // "Feasts" got picked for them; Key now files them under 2, building).
        static readonly Dictionary<int, string> CatToken = new Dictionary<int, string> {
            [0] = "$hud_misc", [1] = "$hud_crafting", [2] = "$hud_building", [3] = "$hud_building2", [4] = "$hud_furniture",
            [6] = "$hud_feasts", [7] = "$hud_food", [8] = "$hud_meads" };
        static string CategoryName(int cat)
        {
            if (CatToken.TryGetValue(cat, out var tok) && Localization.instance != null)
            {
                var s = Localization.instance.Localize(tok);
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("[")) return s;
            }
            return Text.L("Building", "Construction");
        }

        public static string KindName(string key)
        {
            if (key.StartsWith("piece:"))
            {
                var parts = key.Split(':');
                var cat = int.TryParse(parts[1], out var c) ? CategoryName(c) : Text.L("Building", "Construction");
                if (parts.Length < 3) return cat;
                var go = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(parts[2]) : null;
                var tok = go && go.GetComponent<ItemDrop>() is ItemDrop d ? d.m_itemData.m_shared.m_name : null;
                var mat = tok != null && Localization.instance != null ? Localization.instance.Localize(tok) : parts[2];
                return cat + " · " + mat;
            }
            var b = key.StartsWith("item:") ? key.Substring(5) : key;
            return BucketName.TryGetValue(b, out var nm) ? Text.L(nm.en, nm.fr) : b;
        }

        /// The members' shared name if they have one ("Fireworks" for every colour of fireworks), else their sort.
        /// Only discovered members count, so the name never gives away what is still a "?".
        public static string Name(Tree t, string key, IEnumerable<string> shown)
        {
            var names = shown.Select(id => Text.Name(t, id)).ToList();
            if (names.Count >= 2)
            {
                var first = names[0]; int len = first.Length;
                foreach (var s in names.Skip(1))
                {
                    int i = 0; while (i < len && i < s.Length && char.ToLowerInvariant(s[i]) == char.ToLowerInvariant(first[i])) i++;
                    len = i;
                }
                // cut back to a whole word
                var p = first.Substring(0, len);
                if (len < first.Length && first[len] != ' ') { int sp = p.LastIndexOf(' '); p = sp > 0 ? p.Substring(0, sp) : ""; }
                p = p.Trim().TrimEnd(',', '-', ':', '\'');
                foreach (var tail in new[] { " de", " du", " des", " d", " en", " of", " the" })
                    if (p.EndsWith(tail, System.StringComparison.OrdinalIgnoreCase)) p = p.Substring(0, p.Length - tail.Length).Trim();
                if (p.Length >= 4) return p;
            }
            return KindName(key);
        }
    }
}
