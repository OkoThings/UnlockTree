using System;
using System.IO;
using Newtonsoft.Json.Linq;

namespace UnlockTree
{
    /// The tree, built in game by LiveBuilder from the loaded prefabs plus the location facts shipped in the mod
    /// (worlddata.json). Built once per session, the first time the window opens.
    public static class Provider
    {
        static Tree _tree;
        public static string Why = "";

        public static Tree Current
        {
            get
            {
                if (_tree != null) return _tree;
                try
                {
                    _tree = LiveBuilder.Build(WorldData());
                    _tree.Solve();
                    var missing = Array.FindAll(Tree.Eras, e => _tree.Get("biome:" + e)?.Reachable != true);
                    int reach = 0; foreach (var n in _tree.Nodes.Values) if (n.Reachable) reach++;
                    Why = $"built from the game: {reach} reachable steps"
                          + (missing.Length > 0 ? "; WARNING, unreachable biomes: " + string.Join(", ", missing) : "");
                    if (Plugin.DevMode.Value) Dump(_tree);
                }
                catch (Exception e)
                {
                    // no stale fallback: an empty window that says why beats a tree that may be wrong
                    Why = "tree build failed: " + e.Message; Plugin.Log.LogError(e);
                    _tree = new Tree { Source = "failed" };
                }
                Plugin.Log.LogInfo("Unlock Tree: " + Why);
                return _tree;
            }
        }

        public static void Reset() => _tree = null;

        static JObject WorldData()
        {
            using (var s = typeof(Provider).Assembly.GetManifestResourceStream("worlddata.json"))
            using (var rd = new StreamReader(s)) return JObject.Parse(rd.ReadToEnd());
        }

        /// Dev mode: the tree as built, to BepInEx/config/unlocktree.tree.json (copy it to mod/tests/fixtures/tree.json
        /// to update what the tests check).
        static void Dump(Tree t)
        {
            try { File.WriteAllText(Path.Combine(BepInEx.Paths.ConfigPath, "unlocktree.tree.json"), t.ToJson()); }
            catch (Exception e) { Plugin.Log.LogWarning("tree dump: " + e.Message); }
        }
    }
}
