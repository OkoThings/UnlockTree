using System;
using System.Collections.Generic;
using System.Linq;

namespace UnlockTree
{
    /// Picks the tree: built live from the game, or the shipped one when the live build fails or looks wrong.
    public static class Provider
    {
        static Tree _shipped, _tree;
        public static string Why = "";

        public static Tree Shipped { get { if (_shipped == null) { _shipped = Tree.LoadShipped(); _shipped.Solve(); } return _shipped; } }

        public static Tree Current
        {
            get
            {
                if (_tree != null) return _tree;
                try
                {
                    var live = LiveBuilder.Build(Shipped);
                    live.Solve();
                    int lr = live.Nodes.Values.Count(n => n.Reachable), sr = Shipped.Nodes.Values.Count(n => n.Reachable);
                    var missingBiomes = Tree.Eras.Where(e => live.Get("biome:" + e)?.Reachable != true).ToList();
                    if (missingBiomes.Count > 0) Why = "live tree cannot reach " + string.Join(", ", missingBiomes);
                    else if (lr < sr * 0.8) Why = $"live tree reaches only {lr} nodes (shipped: {sr})";
                    else { _tree = live; Why = $"built live from the game: {lr} nodes (shipped tree: {sr})"; }
                    if (Plugin.DevMode.Value) Compare(live, Shipped);
                }
                catch (Exception e) { Why = "live build failed: " + e.Message; Plugin.Log.LogError(e); }
                if (_tree == null) { _tree = Shipped; Why += " - using the shipped tree"; }
                Plugin.Log.LogInfo("Unlock Tree: " + Why);
                return _tree;
            }
        }

        public static void Reset() => _tree = null;

        /// Dev mode: the tree is built twice, by tools/graph.py (shipped) and LiveBuilder (in game), with the same
        /// rules. Log where they disagree, so a rule changed on one side only shows up.
        static void Compare(Tree live, Tree shipped)
        {
            bool R(Tree t, string id) => t.Get(id)?.Reachable == true;
            var ids = live.Nodes.Keys.Union(shipped.Nodes.Keys).ToList();
            var onlyLive = ids.Where(id => R(live, id) && !R(shipped, id)).OrderBy(x => x).ToList();
            var onlyShipped = ids.Where(id => !R(live, id) && R(shipped, id)).OrderBy(x => x).ToList();
            var depth = ids.Where(id => R(live, id) && R(shipped, id) && live.Nodes[id].Depth != shipped.Nodes[id].Depth)
                           .Select(id => $"{id} {shipped.Nodes[id].Depth}->{live.Nodes[id].Depth}").OrderBy(x => x).ToList();
            var parent = ids.Where(id => R(live, id) && R(shipped, id) && live.Nodes[id].Parent != shipped.Nodes[id].Parent)
                            .Select(id => $"{id} {shipped.Nodes[id].Parent}->{live.Nodes[id].Parent}").OrderBy(x => x).ToList();
            string L(List<string> l) => l.Count == 0 ? "none" : $"{l.Count}: " + string.Join(", ", l.Take(40)) + (l.Count > 40 ? "…" : "");
            Plugin.Log.LogInfo($"Live vs shipped tree\n  only live: {L(onlyLive)}\n  only shipped: {L(onlyShipped)}\n  depth: {L(depth)}\n  parent: {L(parent)}");
        }
    }
}
