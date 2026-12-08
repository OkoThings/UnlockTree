using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnlockTree
{
    static class Icons
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Sprite ItemIcon(string prefab)
        {
            var go = prefab != null ? ObjectDB.instance?.GetItemPrefab(prefab) : null;
            return go && go.GetComponent<ItemDrop>() is ItemDrop d ? d.m_itemData.GetIcon() : null;
        }
        static Sprite PieceIcon(string prefab)
        {
            var go = prefab != null ? ZNetScene.instance?.GetPrefab(prefab) : null;
            return go && go.GetComponent<Piece>() is Piece p ? p.m_icon : null;
        }
        /// Icon of a tool tier: the plain tool, not a rare variant that happens to be reachable early.
        /// 0 = one-handed tool of that skill (Stone / Flint / Bronze axe…), 1 = two-handed or dual of that skill
        /// (pickaxes, battleaxes, Early Axes from the curious axe heads), 2 = anything else (bombs, crossbows).
        static int ToolRank(string prefab, string tool)
        {
            var go = ObjectDB.instance?.GetItemPrefab(prefab);
            var sh = go && go.GetComponent<ItemDrop>() is ItemDrop d ? d.m_itemData.m_shared : null;
            if (sh == null) return 3;
            var skill = tool == "pickaxe" ? Skills.SkillType.Pickaxes : Skills.SkillType.Axes;
            if (sh.m_skillType != skill) return 2;
            return sh.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon ? 0 : 1;
        }

        public static Sprite For(Tree t, Node n)
        {
            if (Cache.TryGetValue(n.Id, out var s)) return s;
            switch (n.Kind)
            {
                case "item": s = ItemIcon(n.Id); break;
                case "piece": case "station": s = PieceIcon(n.Id); break;
                case "level": s = PieceIcon(n.Station); break;
                case "tool":
                    s = ItemIcon(n.Options.Select(o => o.Req.FirstOrDefault()).Where(x => x != null)
                        .OrderBy(x => ToolRank(x, n.Tool)).ThenBy(x => t.Get(x)?.Depth ?? Depth.Never).FirstOrDefault());
                    break;
                case "gate": s = ItemIcon(n.Options.SelectMany(o => o.Req).FirstOrDefault()); break;
                case "mob": case "boss":
                    var cd = ZNetScene.instance?.GetPrefab(n.Prefab)?.GetComponent<CharacterDrop>();
                    var drops = cd ? cd.m_drops.Where(d => d.m_prefab).Select(d => d.m_prefab.name).ToList() : new List<string>();
                    s = ItemIcon(drops.FirstOrDefault(d => d.StartsWith("Trophy")) ?? drops.FirstOrDefault());
                    break;
            }
            Cache[n.Id] = s;
            return s;
        }
    }
}
