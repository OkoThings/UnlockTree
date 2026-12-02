using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnlockTree
{
    /// Steps of the same sort that hang off the same parent (the walls you can build once you have wood, the
    /// armour pieces a forge level unlocks) are drawn as one tile. Clicking the tile opens it: its members then
    /// hang off it like any other children.
    public static class Groups
    {
        public const int Min = 3;

        // ItemDrop.ItemData.ItemType -> bucket; several types share one (every kind of weapon, every armour slot)
        static readonly Dictionary<int, string> Bucket = new Dictionary<int, string> {
            [1] = "material", [2] = "consumable", [3] = "weapon", [4] = "weapon", [14] = "weapon", [20] = "weapon", [22] = "weapon",
            [5] = "shield", [6] = "armour", [7] = "armour", [11] = "armour", [12] = "armour", [17] = "armour",
            [9] = "ammo", [23] = "ammo", [13] = "trophy", [15] = "tool", [19] = "tool", [18] = "trinket", [24] = "trinket",
            [16] = "misc", [21] = "fish", [10] = "misc" };
        static readonly Dictionary<string, (string en, string fr)> BucketName = new Dictionary<string, (string, string)> {
            ["material"] = ("Materials", "Matériaux"), ["consumable"] = ("Food & potions", "Nourriture et potions"),
            ["weapon"] = ("Weapons", "Armes"), ["shield"] = ("Shields", "Boucliers"), ["armour"] = ("Armour", "Armures"),
            ["ammo"] = ("Ammunition", "Munitions"), ["trophy"] = ("Trophies", "Trophées"), ["tool"] = ("Tools", "Outils"),
            ["trinket"] = ("Trinkets", "Bibelots"), ["misc"] = ("Miscellaneous", "Divers"), ["fish"] = ("Fish", "Poissons"),
            ["mob"] = ("Creatures", "Créatures"), ["piece"] = ("Building", "Construction") };

        /// The sort of a step, for grouping; null = never grouped (biomes, bosses, stations, tools tiers...).
        public static string Key(Node n)
        {
            switch (n.Kind)
            {
                case "piece":
                    // build-menu category, then main material: "Building · Wood", "Building · Stone"...
                    var pc = ZNetScene.instance ? ZNetScene.instance.GetPrefab(n.Id)?.GetComponent<Piece>() : null;
                    if (!pc) return "piece";
                    var main = pc.m_resources?.Where(r => r.m_resItem).OrderByDescending(r => r.m_amount).FirstOrDefault()?.m_resItem;
                    return "piece:" + (int)pc.m_category + (main ? ":" + main.name : "");
                case "item": return Bucket.TryGetValue(n.ItemType, out var b) ? "item:" + b : "item:misc";
                case "mob": return "mob";
            }
            return null;
        }

        // piece category -> the label token its build menu shows ($hud_building, $hud_furniture...)
        static Dictionary<int, string> _catTokens;
        static string CategoryName(int cat)
        {
            if (_catTokens == null)
            {
                _catTokens = new Dictionary<int, string>();
                foreach (var go in ObjectDB.instance ? ObjectDB.instance.m_items : new List<GameObject>())
                {
                    var table = go && go.GetComponent<ItemDrop>() is ItemDrop d ? d.m_itemData.m_shared.m_buildPieces : null;
                    if (!table || table.m_categories == null || table.m_categoryLabels == null) continue;
                    for (int i = 0; i < table.m_categories.Count && i < table.m_categoryLabels.Count; i++)
                        if (table.m_categoryLabels[i].StartsWith("$") && !_catTokens.ContainsKey((int)table.m_categories[i]))
                            _catTokens[(int)table.m_categories[i]] = table.m_categoryLabels[i];
                }
            }
            if (_catTokens.TryGetValue(cat, out var tok) && Localization.instance != null)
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
