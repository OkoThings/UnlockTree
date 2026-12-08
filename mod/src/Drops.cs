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
        public static Dictionary<string, T> Easiest<T>(IDictionary<string, List<string>> mobDrops, IDictionary<string, T> mobDepth) where T : IComparable<T>
        {
            var easiest = new Dictionary<string, T>();
            foreach (var kv in mobDrops)
                if (mobDepth.TryGetValue(kv.Key, out var md))
                    foreach (var d in kv.Value) easiest[d] = easiest.TryGetValue(d, out var e) && e.CompareTo(md) <= 0 ? e : md;
            return easiest;
        }

        /// can owning `drop` prove a kill of a creature at `depth`?
        public static bool Proves<T>(string drop, T depth, IDictionary<string, T> easiest) where T : IComparable<T> =>
            !easiest.TryGetValue(drop, out var e) || depth.CompareTo(e) <= 0;
    }
}
