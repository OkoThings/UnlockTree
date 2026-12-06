using System;
using System.Collections.Generic;

namespace UnlockTree
{
    /// Owning a creature's trophy (or loot only one or two creatures give) counts as having killed it. A drop
    /// several creatures give only proves the easiest of them: the Dvergr trophy comes from the Mistlands rogues
    /// and mages, but also from the Ashlands dvergr and the Deep North prisoner, and owning it says nothing
    /// about the Deep North.
    public static class Drops
    {
        /// drop prefab -> smallest tree depth among the creatures that give it (creatures not in the tree ignored)
        public static Dictionary<string, int> Easiest(IDictionary<string, List<string>> mobDrops, IDictionary<string, int> mobDepth)
        {
            var easiest = new Dictionary<string, int>();
            foreach (var kv in mobDrops)
                if (mobDepth.TryGetValue(kv.Key, out var md))
                    foreach (var d in kv.Value) easiest[d] = easiest.TryGetValue(d, out var e) ? Math.Min(e, md) : md;
            return easiest;
        }

        /// can owning `drop` prove a kill of a creature at `depth`?
        public static bool Proves(string drop, int depth, IDictionary<string, int> easiest) =>
            !easiest.TryGetValue(drop, out var e) || depth <= e;
    }
}
