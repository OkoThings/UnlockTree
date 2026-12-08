using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace UnlockTree
{
    /// One theme's tree: every node of the page (what isn't discovered yet is drawn as a "?"), with leaves of the
    /// same sort under the same parent folded into one group tile.
    public class View
    {
        public string Theme;
        public HashSet<string> Shown = new HashSet<string>();                                // tiles on the page
        public Dictionary<string, string> Parent = new Dictionary<string, string>();       // theme parent (drawn edge)
        public Dictionary<string, List<string>> Kids = new Dictionary<string, List<string>>();
        public List<string> Roots = new List<string>();
        public int Done, Total;
        // groups: "group:<parent>|<sort>" -> its members, which aren't tiles of their own (the window shows them in a
        // floating panel when the group is opened)
        public Dictionary<string, List<string>> Groups = new Dictionary<string, List<string>>();
        public Dictionary<string, string> GroupKey = new Dictionary<string, string>();
        public Dictionary<string, string> GroupOf = new Dictionary<string, string>();

        public static View Build(Tree t, Func<string, bool> isDone, string theme, Dictionary<string, HashSet<string>> themes)
        {
            var v = new View { Theme = theme };
            bool In(string id) => themes.TryGetValue(id, out var s) && s.Contains(theme);
            // theme parent: nearest ancestor (through the real requirement tree) that is in this theme
            string Tp(Node n)
            {
                var seen = new HashSet<string>();
                for (var a = t.Get(n.Parent); a != null && seen.Add(a.Id); a = t.Get(a.Parent))
                    if (In(a.Id)) return a.Id;
                return null;
            }
            var members = t.Nodes.Values.Where(n => n.Reachable && In(n.Id)).ToList();
            var tp = members.ToDictionary(n => n.Id, Tp);
            v.Total = members.Count; v.Done = members.Count(n => isDone(n.Id));
            // the whole tree is always drawn (its shape is laid out by hand); what isn't discovered yet is a "?"
            foreach (var n in members) v.Shown.Add(n.Id);
            foreach (var id in v.Shown)
            {
                var pa = tp[id];
                if (pa != null && v.Shown.Contains(pa))
                {
                    v.Parent[id] = pa;
                    if (!v.Kids.TryGetValue(pa, out var l)) v.Kids[pa] = l = new List<string>();
                    l.Add(id);
                }
                else v.Roots.Add(id);
            }
            // children: by depth, biomes last so the biome spine runs along the bottom of each branch
            int Key(string id) => t.Nodes[id].Kind == "biome" ? 1 : 0;
            foreach (var l in v.Kids.Values)
                l.Sort((a, b) =>
                {
                    int k = Key(a).CompareTo(Key(b)); if (k != 0) return k;
                    int d = t.Nodes[a].Depth.CompareTo(t.Nodes[b].Depth); return d != 0 ? d : string.CompareOrdinal(a, b);
                });
            // Ocean always on top, then the other root biomes, then anything else
            v.Roots = v.Roots.OrderBy(r => r == "biome:Ocean" ? 0 : 1).ThenBy(r => t.Nodes[r].Kind == "biome" ? 0 : 1).ThenBy(r => t.Nodes[r].Depth).ToList();

            // leaves of the same sort under the same parent become one tile
            void Group(string pa, List<string> kids)
            {
                var leaves = kids.Where(k => !v.Kids.ContainsKey(k)).ToList();
                foreach (var g in leaves.GroupBy(k => UnlockTree.Groups.Key(t.Nodes[k])).Where(g => g.Key != null && g.Count() >= UnlockTree.Groups.Min).ToList())
                {
                    var ms = g.ToList(); var gid = "group:" + (pa ?? "") + "|" + g.Key;
                    v.Groups[gid] = ms; v.GroupKey[gid] = g.Key;
                    int at = kids.IndexOf(ms[0]);
                    kids.RemoveAll(x => ms.Contains(x)); kids.Insert(Math.Min(at, kids.Count), gid);
                    v.Shown.Add(gid);
                    if (pa != null) v.Parent[gid] = pa;
                    foreach (var m in ms) v.GroupOf[m] = gid;
                    foreach (var m in ms) { v.Shown.Remove(m); v.Parent.Remove(m); }
                }
            }
            foreach (var pa in v.Kids.Keys.ToList()) Group(pa, v.Kids[pa]);
            Group(null, v.Roots);
            return v;
        }
    }
}
