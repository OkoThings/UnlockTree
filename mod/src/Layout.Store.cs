using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace UnlockTree
{
    /// The game side of Layout: the hand layout shipped in the mod, or the dev working copy in BepInEx/config.
    public static partial class Layout
    {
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
        static Layout() { Offset = Stored; }
        static (float c, float r) Stored(string theme, string id) => Saved.TryGetValue(Key(theme, id), out var o) ? (o[0], o[1]) : (0, 0);
        public static void Move(string theme, string id, float dc, float dr)
        {
            var (c, r) = Offset(theme, id); c += dc; r += dr;
            if (Math.Abs(c) < .01f && Math.Abs(r) < .01f) Saved.Remove(Key(theme, id)); else Saved[Key(theme, id)] = new[] { c, r };
            Save();
        }
        public static void ResetTheme(string theme) { foreach (var k in Saved.Keys.Where(k => k.StartsWith(theme + "|")).ToList()) Saved.Remove(k); Save(); }

    }
}
