using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace UnlockTree
{
    /// Places a page: a compact left-to-right tree along the biome/boss spine (see Place), plus the offsets dragged
    /// by hand in dev mode (per theme, saved to unlocktree.layout.json).
    public static class Layout
    {
        public const float CW = 112, CH = 104;
        static Dictionary<string, float[]> _saved;
        static string FilePath => Path.Combine(BepInEx.Paths.ConfigPath, "unlocktree.layout.json");

        // Players use the layout shipped inside the mod. In dev mode the working copy in BepInEx/config is
        // loaded and saved instead; deploy.sh embeds it in the next build.
        public static Dictionary<string, float[]> Saved
        {
            get
            {
                if (_saved != null) return _saved;
                try
                {
                    string json = null;
                    if (Plugin.DevMode.Value && File.Exists(FilePath)) json = File.ReadAllText(FilePath);
                    else
                        using (var st = typeof(Layout).Assembly.GetManifestResourceStream("unlocktree.layout.json"))
                            if (st != null) using (var rd = new StreamReader(st)) json = rd.ReadToEnd();
                    if (json != null) _saved = JsonConvert.DeserializeObject<Dictionary<string, float[]>>(json);
                    if (_saved != null && !_saved.ContainsKey("_v2")) { Plugin.Log.LogWarning("old layout format (absolute positions) ignored"); _saved = null; }
                }
                catch (Exception e) { Plugin.Log.LogWarning("layout unreadable, using the automatic one: " + e.Message); }
                return _saved = _saved ?? new Dictionary<string, float[]> { ["_v2"] = new float[] { 2, 0 } };
            }
        }
        static void Save()
        {
            if (!Plugin.DevMode.Value) return;
            try { File.WriteAllText(FilePath, JsonConvert.SerializeObject(Saved, Formatting.Indented)); } catch (Exception e) { Plugin.Log.LogWarning(e.Message); }
        }
        public static string Key(string theme, string id) => theme + "|" + id;
        // A hand move is an offset (columns, rows) from the automatic spot. It applies to the node and its whole
        // branch; a grid of leaves moves as one ("block:<parent>").
        public static string BlockKey(string from) => "block:" + from;
        public static (float c, float r) Offset(string theme, string id) => Saved.TryGetValue(Key(theme, id), out var o) ? (o[0], o[1]) : (0, 0);
        public static void Move(string theme, string id, float dc, float dr)
        {
            var (c, r) = Offset(theme, id); c += dc; r += dr;
            if (Math.Abs(c) < .01f && Math.Abs(r) < .01f) Saved.Remove(Key(theme, id)); else Saved[Key(theme, id)] = new[] { c, r };
            Save();
        }
        public static void ResetTheme(string theme) { foreach (var k in Saved.Keys.Where(k => k.StartsWith(theme + "|")).ToList()) Saved.Remove(k); Save(); }

        /// A box of leaf children drawn as a grid (one edge from the parent to the box instead of one per leaf).
        public class Block { public string From; public float C, R; public int Cols, Rows; public List<string> Ids = new List<string>(); }
        public static List<Block> Blocks = new List<Block>();

        // A placed subtree, relative to its root: cells, the leaf grids, and per column the rows it covers.
        class Shape
        {
            public List<(string id, int c, int r)> Cells = new List<(string, int, int)>();
            public List<Block> Blocks = new List<Block>();
            public Dictionary<int, (int top, int bottom)> Cols = new Dictionary<int, (int, int)>();
            public void Add(string id, int c, int r)
            {
                Cells.Add((id, c, r));
                Cols[c] = Cols.TryGetValue(c, out var x) ? (Math.Min(x.top, r), Math.Max(x.bottom, r)) : (r, r);
            }
            // lowest offset at which `other` fits under what is already here, column by column
            public int Fit(Shape other, int gap)
            {
                int y = int.MinValue;
                foreach (var kv in other.Cols)
                    if (Cols.TryGetValue(kv.Key, out var mine)) y = Math.Max(y, mine.bottom + 1 + gap - kv.Value.top);
                return y == int.MinValue ? (Cols.Count == 0 ? 0 : Cols.Values.Min(x => x.top)) : y;
            }
            public void Merge(Shape o, int dc, int dr)
            {
                foreach (var (id, c, r) in o.Cells) Add(id, c + dc, r + dr);
                foreach (var b in o.Blocks) { b.C += dc; b.R += dr; Blocks.Add(b); }
            }
        }

        /// Compact left-to-right tree: leaf children in rows of up to 5, at most 3 rows (wider rows beyond 15),
        /// sub-branches stacked as tightly as their columns allow. Hand-placed nodes (dev layout) win.
        public static Dictionary<string, (float c, float r)> Place(View v, Tree t)
        {
            // The spine: biomes and bosses. At every node, the child whose branch leads to the most of them continues
            // on the same row, so the whole progression (Meadows, Eikthyr, Black Forest, The Elder…) reads along one
            // line, with everything else hanging below it.
            var spineCount = new Dictionary<string, int>();
            int Spine(string id)
            {
                if (spineCount.TryGetValue(id, out var c)) return c;
                var k = t.Get(id)?.Kind;
                c = k == "biome" || k == "boss" ? 1 : 0;
                if (v.Kids.TryGetValue(id, out var ks)) foreach (var x in ks) c += Spine(x);
                return spineCount[id] = c;
            }
            Shape Walk(string id)
            {
                var sh = new Shape(); sh.Add(id, 0, 0);
                var kids = v.Kids.TryGetValue(id, out var l) ? l : new List<string>();
                var main = kids.Where(k => Spine(k) > 0).OrderByDescending(Spine).ThenBy(k => t.Get(k)?.Depth ?? 0).FirstOrDefault();
                var leaves = kids.Where(k => k != main && (!v.Kids.ContainsKey(k) || v.Kids[k].Count == 0)).ToList();
                var inner = kids.Where(k => k != main).Except(leaves).ToList();
                // On the spine, this node's own branches hang below it (from row 1) and the next spine step comes after
                // the widest of them, so every step has room for its items instead of all of them stacking downwards.
                int top = main == null ? 0 : 1;
                if (leaves.Count > 0)
                {
                    int n = leaves.Count; var (rows, cols) = Grid.Leaves(n);
                    var blk = new Block { From = id, C = 1, R = top, Cols = cols, Rows = rows };
                    for (int i = 0; i < n; i++) { sh.Add(leaves[i], 1 + i % cols, top + i / cols); blk.Ids.Add(leaves[i]); }
                    if (n > 1) sh.Blocks.Add(blk);
                }
                foreach (var k in inner)
                {
                    var sub = Walk(k);
                    var shifted = new Shape(); foreach (var (cid, c, r) in sub.Cells) shifted.Add(cid, c + 1, r);   // contour only, blocks untouched
                    int y = sh.Cells.Count == 1 ? top : Math.Max(sh.Fit(shifted, 0), top);
                    sh.Merge(sub, 1, y);
                }
                if (main != null) sh.Merge(Walk(main), sh.Cols.Keys.Max() + 1, 0);
                return sh;
            }
            var all = new Shape();
            foreach (var root in v.Roots)
            {
                var s = Walk(root);
                all.Merge(s, 0, all.Cells.Count == 0 ? 0 : Math.Max(all.Fit(s, 1), 0));
            }
            var auto = all.Cells.ToDictionary(x => x.id, x => ((float)x.c, (float)x.r));
            Blocks = all.Blocks;
            // hand offsets: a node's own, plus its block's, plus every ancestor's (the branch follows its parent)
            var blockOf = new Dictionary<string, Block>();
            foreach (var bl in Blocks) foreach (var id in bl.Ids) blockOf[id] = bl;
            var cum = new Dictionary<string, (float c, float r)>();
            (float c, float r) Cum(string id)
            {
                if (cum.TryGetValue(id, out var x)) return x;
                var o = Offset(v.Theme, id);
                if (blockOf.TryGetValue(id, out var bl)) { var bo = Offset(v.Theme, BlockKey(bl.From)); o = (o.c + bo.c, o.r + bo.r); }
                if (v.Parent.TryGetValue(id, out var pa)) { var po = Cum(pa); o = (o.c + po.c, o.r + po.r); }
                return cum[id] = o;
            }
            var pos = new Dictionary<string, (float c, float r)>();
            foreach (var kv in auto) { var o = Cum(kv.Key); pos[kv.Key] = (kv.Value.Item1 + o.c, kv.Value.Item2 + o.r); }
            foreach (var bl in Blocks)
            {
                var o = Cum(bl.From); var bo = Offset(v.Theme, BlockKey(bl.From));
                bl.C += o.c + bo.c; bl.R += o.r + bo.r;
            }
            return pos;
        }
    }
}
