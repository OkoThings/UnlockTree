using System;
using System.Collections.Generic;
using System.Linq;

namespace UnlockTree
{
    /// What the save shows ("facts": a known item or recipe name, a kill by creature name, an owned trophy...)
    /// proves steps done. A fact several steps share proves only the easiest of them: the Dvergr trophy comes from
    /// the Mistlands dvergr but also from the Deep North prisoner, and a "$enemy_greydwarf" kill can be a Meadows
    /// greydwarf or the Deep North's frozen one; neither says anything about the Deep North.
    public static class Evidence
    {
        /// The steps proven: those with a fact the save has, for which they are among the easiest steps sharing it.
        /// factsOf: step -> facts that would show it; depth: step -> how far into the game it is.
        public static HashSet<string> Proven<T>(IDictionary<string, List<string>> factsOf, IDictionary<string, T> depth, Func<string, bool> has)
            where T : IComparable<T>
        {
            var easiest = Easiest(factsOf, depth);
            var done = new HashSet<string>();
            foreach (var kv in factsOf)
                if (depth.TryGetValue(kv.Key, out var d) && kv.Value.Any(f => has(f) && Proves(f, d, easiest))) done.Add(kv.Key);
            return done;
        }

        /// fact -> smallest depth among the steps it could prove (steps without a depth ignored)
        public static Dictionary<string, T> Easiest<T>(IDictionary<string, List<string>> factsOf, IDictionary<string, T> depth) where T : IComparable<T>
        {
            var easiest = new Dictionary<string, T>();
            foreach (var kv in factsOf)
                if (depth.TryGetValue(kv.Key, out var md))
                    foreach (var f in kv.Value) easiest[f] = easiest.TryGetValue(f, out var e) && e.CompareTo(md) <= 0 ? e : md;
            return easiest;
        }

        /// can `fact` prove a step at `depth`?
        public static bool Proves<T>(string fact, T depth, IDictionary<string, T> easiest) where T : IComparable<T> =>
            !easiest.TryGetValue(fact, out var e) || depth.CompareTo(e) <= 0;
    }
}
