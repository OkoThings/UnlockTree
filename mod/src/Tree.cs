using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace UnlockTree
{
    /// One way of getting a node: every requirement is needed (AND). How = what the game data says
    /// about it (craft at X, dropped by Y at 5%, mine Z...), one entry per source that gives this option.
    public class Option
    {
        public List<string> Req = new List<string>();
        public List<JObject> How = new List<JObject>();
    }

    public class Node
    {
        public string Id, Kind, Token, En, Fr, Prefab, Station, Tool;
        public int ItemType = -1, Level, Tier;
        public List<string> Exts;              // level nodes: station extensions that count
        public List<Option> Options = new List<Option>();
        // solved
        public Depth Depth = Depth.Never; public int Era;
        public Option Best;
        public string Parent;
        public bool Reachable => Depth != Depth.Never;
        public double Imp; public int ImpRank, ImpTier;   // Importance.Compute

        public void Add(IEnumerable<string> req, JObject how)
        {
            var r = req.ToList();
            var o = Options.FirstOrDefault(x => x.Req.Count == r.Count && !x.Req.Except(r).Any());
            if (o == null) { o = new Option { Req = r }; Options.Add(o); }
            if (how != null && o.How.Count < 12 && !o.How.Any(h => JToken.DeepEquals(h, how))) o.How.Add(how);
        }
    }

    /// How far into the game a step is: bosses killed on the way, then steps. Compared bosses first, so anything
    /// behind a boss comes after any crafting chain that doesn't need it (iron after the Elder comes after Forge 2,
    /// the spices sold once Fader is dead come after the longest Ashlands recipe).
    public readonly struct Depth : IComparable<Depth>, IEquatable<Depth>
    {
        public readonly int Bosses, Steps;
        public Depth(int bosses, int steps) { Bosses = bosses; Steps = steps; }
        public static readonly Depth Start = new Depth(0, 0), Never = new Depth(int.MaxValue, int.MaxValue);
        /// one more step; a boss kill counts as a boss instead
        public Depth Next(bool bossKill) => bossKill ? new Depth(Bosses + 1, Steps) : new Depth(Bosses, Steps + 1);
        public static Depth Max(Depth a, Depth b) => a >= b ? a : b;
        public int CompareTo(Depth o) => Bosses != o.Bosses ? Bosses.CompareTo(o.Bosses) : Steps.CompareTo(o.Steps);
        public bool Equals(Depth o) => Bosses == o.Bosses && Steps == o.Steps;
        public override bool Equals(object o) => o is Depth d && Equals(d);
        public override int GetHashCode() => Bosses * 7919 + Steps;
        public static bool operator <(Depth a, Depth b) => a.CompareTo(b) < 0;
        public static bool operator >(Depth a, Depth b) => a.CompareTo(b) > 0;
        public static bool operator <=(Depth a, Depth b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Depth a, Depth b) => a.CompareTo(b) >= 0;
        public static bool operator ==(Depth a, Depth b) => a.Equals(b);
        public static bool operator !=(Depth a, Depth b) => !a.Equals(b);
        public override string ToString() => Bosses + " bosses + " + Steps;
    }

    public class Tree
    {
        public static readonly string[] Eras = { "Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "AshLands", "DeepNorth" };
        public Dictionary<string, Node> Nodes = new Dictionary<string, Node>();
        public string Source = "?";
        public Dictionary<string, List<string>> Unlocks = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> MobDrops;
        public int ImpTotal;

        public Node Get(string id) => id != null && Nodes.TryGetValue(id, out var n) ? n : null;

        public Node Make(string id, string kind, string token)
        {
            if (!Nodes.TryGetValue(id, out var n)) Nodes[id] = n = new Node { Id = id, Kind = kind, Token = token };
            return n;
        }

        // ---- JSON: the dev dump of the tree built in game (DevMode), and the tests' fixture ----
        public static Tree FromJson(string json)
        {
            var j = JObject.Parse(json);
            var t = new Tree { Source = (string)j["source"] ?? "json" };
            foreach (JObject o in j["nodes"])
            {
                var n = t.Make((string)o["id"], (string)o["kind"], (string)o["token"]);
                n.En = (string)o["en"]; n.Fr = (string)o["fr"]; n.Prefab = (string)o["prefab"];
                n.ItemType = (int?)o["itype"] ?? -1; n.Station = (string)o["station"]; n.Level = (int?)o["level"] ?? 0;
                n.Tool = (string)o["tool"]; n.Tier = (int?)o["tier"] ?? 0;
                n.Exts = o["exts"]?.Type == JTokenType.Array ? o["exts"].Select(x => (string)x).ToList() : null;
                foreach (JObject op in o["options"])
                {
                    var opt = new Option { Req = op["r"].Select(x => (string)x).ToList() };
                    foreach (JObject h in op["h"]) opt.How.Add(h);
                    n.Options.Add(opt);
                }
            }
            if (j["mobDrops"] is JObject md) t.MobDrops = md.Properties().ToDictionary(p => p.Name, p => p.Value.Select(x => (string)x).ToList());
            return t;
        }

        public string ToJson()
        {
            var nodes = new JArray();
            foreach (var n in Nodes.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
                nodes.Add(new JObject {
                    ["id"] = n.Id, ["kind"] = n.Kind, ["token"] = n.Token, ["en"] = n.En, ["fr"] = n.Fr, ["prefab"] = n.Prefab,
                    ["itype"] = n.ItemType, ["station"] = n.Station, ["level"] = n.Kind == "level" ? n.Level : 0, ["tool"] = n.Tool, ["tier"] = n.Tier,
                    ["exts"] = n.Exts == null ? null : new JArray(n.Exts),
                    ["options"] = new JArray(n.Options.Select(o => new JObject { ["r"] = new JArray(o.Req), ["h"] = new JArray(o.How) })) });
            var j = new JObject { ["source"] = Source, ["nodes"] = nodes };
            if (MobDrops != null) j["mobDrops"] = JObject.FromObject(MobDrops);
            return j.ToString(Newtonsoft.Json.Formatting.None);
        }

        /// Killing a boss (its first phase: later phases of the same fight don't count again).
        public bool BossKill(Node n, Option o) => n.Kind == "boss" && !o.Req.Any(r => Get(r)?.Kind == "boss");
        /// The depth an option gives: its hardest requirement, one step (or one boss) further.
        public Depth Via(Node n, Option o) =>
            o.Req.Count == 0 ? Depth.Start : o.Req.Select(r => Nodes[r].Depth).Aggregate(Depth.Max).Next(BossKill(n, o));

        // ---- solve: depth (shortest way through the hardest requirement), era (biome), parent ----
        public void Solve()
        {
            foreach (var n in Nodes.Values) { n.Depth = Depth.Never; n.Best = null; n.Parent = null; }
            Depths();
            foreach (var n in Nodes.Values.Where(x => x.Kind == "level" && x.Exts != null))
            {
                LevelOptions(n);
                if (n.Reachable) n.Best = n.Options[0];
            }
            var prio = new Dictionary<string, int> { { "biome", 4 }, { "boss", 3 }, { "gate", 3 }, { "level", 2 }, { "station", 2 }, { "tool", 1 } };
            foreach (var n in Nodes.Values.Where(x => x.Reachable).OrderBy(x => x.Depth))
            {
                if (n.Kind == "biome")
                {
                    var b = n.Id.Substring(6); int e = Array.IndexOf(Eras, b); n.Era = e < 0 ? 0 : e;
                    continue;
                }
                var reqs = n.Best.Req.Where(r => Get(r)?.Reachable == true).ToList();
                n.Era = reqs.Count == 0 ? 0 : reqs.Max(r => Nodes[r].Era);
                if (reqs.Count > 0)
                    n.Parent = reqs.OrderByDescending(r => Nodes[r].Era).ThenByDescending(r => Nodes[r].Depth)
                                   .ThenByDescending(r => prio.TryGetValue(Nodes[r].Kind, out var p) ? p : 0).First();
            }
            foreach (var n in Nodes.Values.Where(x => x.Kind == "biome" && x.Reachable && x.Best != null))
            {
                var reqs = n.Best.Req.Where(r => Get(r)?.Reachable == true).ToList();
                if (reqs.Count > 0) n.Parent = reqs.OrderByDescending(r => Nodes[r].Depth).First();
            }
            Unlocks.Clear();
            foreach (var n in Nodes.Values.Where(x => x.Reachable))
                foreach (var o in n.Options)
                    if (o.Req.All(r => Get(r)?.Reachable == true))
                        foreach (var r in o.Req.Distinct())
                        {
                            if (r == n.Id) continue;
                            if (!Unlocks.TryGetValue(r, out var l)) Unlocks[r] = l = new List<string>();
                            if (!l.Contains(n.Id)) l.Add(n.Id);
                        }
            Importance.Compute(this);
        }

        /// Knuth's generalisation of Dijkstra to AND/OR graphs: nodes are settled shallowest first; an option is
        /// ready once all its requirements are settled, and it is deeper than each of them (step >= 1), so a node's
        /// depth is final when it leaves the queue. Station levels (any k extensions) settle when their previous
        /// level and k extensions are settled: extensions settle in depth order, so the k-th is the k-th shallowest.
        void Depths()
        {
            var missing = new Dictionary<Option, int>();                        // requirements not settled yet
            var waiting = new Dictionary<string, List<(Node n, Option o)>>();   // requirement -> options needing it
            var levels = new Dictionary<string, List<Node>>();                  // previous level / extension -> levels
            var extDepths = new Dictionary<Node, List<Depth>>();                  // settled extensions, shallowest first
            var bestRank = new Dictionary<Node, int>();                         // ties go to the option listed first
            var queue = new SortedSet<(Depth d, string id)>();
            var settled = new HashSet<string>();
            void Offer(Node n, Option o, Depth v, int rank)
            {
                if (v > n.Depth || v == n.Depth && bestRank[n] <= rank) return;
                if (n.Reachable) queue.Remove((n.Depth, n.Id));
                n.Depth = v; n.Best = o; bestRank[n] = rank; queue.Add((v, n.Id));
            }
            void Add<T>(Dictionary<string, List<T>> m, string k, T v) { if (!m.TryGetValue(k, out var l)) m[k] = l = new List<T>(); l.Add(v); }
            string Prev(Node n) => n.Level <= 2 ? n.Station : n.Station + "@" + (n.Level - 1);

            foreach (var n in Nodes.Values)
            {
                if (n.Kind == "level" && n.Exts != null)
                {
                    extDepths[n] = new List<Depth>();
                    Add(levels, Prev(n), n);
                    foreach (var e in n.Exts.Distinct()) Add(levels, e, n);
                    continue;
                }
                for (int i = 0; i < n.Options.Count; i++)
                {
                    var o = n.Options[i]; var req = o.Req.Distinct().ToList();
                    missing[o] = req.Count;
                    foreach (var r in req) Add(waiting, r, (n, o));
                    if (req.Count == 0) Offer(n, o, Depth.Start, i);
                }
            }
            while (queue.Count > 0)
            {
                var id = queue.Min.id; queue.Remove(queue.Min); settled.Add(id);
                if (waiting.TryGetValue(id, out var ws))
                    foreach (var (n, o) in ws)
                        if (--missing[o] == 0 && !settled.Contains(n.Id))
                            Offer(n, o, Via(n, o), n.Options.IndexOf(o));
                if (levels.TryGetValue(id, out var ls))
                    foreach (var n in ls.Distinct().Where(x => !settled.Contains(x.Id)))
                    {
                        var ds = extDepths[n]; int k = n.Level - 1;
                        if (n.Exts.Contains(id)) ds.Add(Nodes[id].Depth);
                        if (ds.Count >= k && settled.Contains(Prev(n)))
                            Offer(n, null, Depth.Max(Nodes[Prev(n)].Depth, ds[k - 1]).Next(false), 0);
                    }
            }
        }

        // station level L needs level L-1 plus one more extension: the easiest one not yet counted
        void LevelOptions(Node n)
        {
            if (n.Exts == null) return;
            var exts = n.Exts.Where(e => Nodes.ContainsKey(e)).OrderBy(e => Nodes[e].Depth).ToList();
            int k = n.Level - 1;
            string prev = k <= 1 ? n.Station : n.Station + "@" + k;
            var keepHow = n.Options.FirstOrDefault()?.How;
            n.Options.Clear();
            if (exts.Count >= k && Nodes.ContainsKey(prev))
                n.Options.Add(new Option { Req = new List<string> { prev, exts[k - 1] },
                    How = keepHow ?? new List<JObject> { new JObject { ["t"] = "level", ["level"] = n.Level, ["exts"] = new JArray(n.Exts) } } });
        }
    }
}
