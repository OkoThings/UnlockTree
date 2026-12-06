using System.Collections.Generic;
using System.Linq;

namespace UnlockTree
{
    /// Tree rules that don't need the game, kept here so the tests can check them (LiveBuilder applies them).
    public static class Rules
    {
        /// HitData.DamageModifier Immune (3) or Ignore (4)
        public static bool Immune(int modifier) => modifier == 3 || modifier == 4;

        /// Which tool breaks a rock, tree or other breakable thing, from its minimum tool tier and damage modifiers
        /// (null when it has none). Returns the tool kinds that work, each one a way of getting what it drops
        /// ("chop" = axe, "pickaxe"; "" = no tool needed), and the verb shown for it.
        ///   trees, or only chop damage gets through: an axe of that tier
        ///   only pickaxe damage gets through: a pickaxe of that tier
        ///   a tier but no single damage type (Yggdrasil shoots): any tool of that tier that can hit it
        ///   neither: anything breaks it
        public static (List<string> kinds, string verb) Breaking(int tier, bool tree, IDictionary<string, int> mods)
        {
            bool Imm(string k) => mods != null && mods.TryGetValue(k, out var v) && Immune(v);
            bool Only(string k) => mods != null && mods.Count > 0 && mods.Keys.Where(x => x != k).All(Imm);
            if (tree || Only("chop")) return (new List<string> { "chop" }, "chop");
            if (Only("pickaxe")) return (new List<string> { "pickaxe" }, "mine");
            if (tier > 0)
            {
                var kinds = new[] { "chop", "pickaxe" }.Where(k => !Imm(k)).ToList();
                return (kinds.Count > 0 ? kinds : new List<string> { "pickaxe" }, "break");
            }
            return (new List<string> { "" }, "break");
        }
    }
}
