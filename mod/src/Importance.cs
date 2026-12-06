using System.Collections.Generic;
using System.Linq;

namespace UnlockTree
{
    /// How useful a step is for getting *other* things, PageRank style: a step passes
    /// its weight on to what it needs, split between its ways of getting it (OR), then between that way's
    /// requirements (AND). Things many steps need, or that a few very useful steps need, rank high.
    public static class Importance
    {
        public static void Compute(Tree t)
        {
            var keep = t.Nodes.Values.Where(n => n.Reachable).ToList();
            var users = new Dictionary<string, List<(Node x, double w)>>();
            foreach (var x in keep)
            {
                var opts = x.Options.Where(o => o.Req.All(r => t.Get(r)?.Reachable == true)).ToList();
                foreach (var o in opts)
                {
                    var rs = o.Req.Distinct().Where(r => r != x.Id).ToList();
                    foreach (var r in rs)
                    {
                        if (!users.TryGetValue(r, out var l)) users[r] = l = new List<(Node, double)>();
                        l.Add((x, 1.0 / (opts.Count * rs.Count)));
                    }
                }
            }
            int N = keep.Count; const double d = .85;
            var s = keep.ToDictionary(n => n.Id, n => 1.0 / N);
            for (int k = 0; k < 60; k++)
                s = keep.ToDictionary(n => n.Id, n => (1 - d) / N + d * (users.TryGetValue(n.Id, out var l) ? l.Sum(u => s[u.x.Id] * u.w) : 0));
            var order = keep.OrderByDescending(n => s[n.Id]).ToList();
            var used = order.Where(n => users.ContainsKey(n.Id)).ToList();
            for (int k = 0; k < order.Count; k++) { order[k].Imp = s[order[k].Id]; order[k].ImpRank = k + 1; order[k].ImpTier = 0; }
            double[] cut = { .05, .15, .35, .65 };
            for (int k = 0; k < used.Count; k++)
            {
                int tier = 1;
                for (int c = 0; c < cut.Length; c++) if (k < cut[c] * used.Count) { tier = 5 - c; break; }
                used[k].ImpTier = tier;
            }
            t.ImpTotal = order.Count;
        }
    }
}
