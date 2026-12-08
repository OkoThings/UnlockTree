using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UnlockTree.Tests
{
    /// A tree built in game (fixtures/tree.json, dumped by the mod in DevMode), solved like in game.
    public class GameTreeTests
    {
        static readonly Tree T = Load();
        internal static Tree Load()
        {
            var t = Tree.FromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "tree.json")));
            t.Solve(); return t;
        }

        [Fact]
        public void LoadsAndReachesMostNodes()
        {
            Assert.True(T.Nodes.Count > 1000);
            Assert.True(T.Nodes.Values.Count(n => n.Reachable) > T.Nodes.Count * 0.8);
        }

        [Fact]
        public void EveryBiomeIsReachableInProgressionOrder()
        {
            var depths = Tree.Eras.Select(e => T.Get("biome:" + e)).ToList();
            Assert.All(depths, b => Assert.True(b != null && b.Reachable, "unreachable biome"));
            for (int i = 1; i < depths.Count; i++)
                Assert.True(depths[i].Depth > depths[i - 1].Depth, $"{depths[i].Id} not after {depths[i - 1].Id}");
        }

        [Fact]
        public void ParentsAreReachableAndAcyclic()
        {
            foreach (var n in T.Nodes.Values.Where(n => n.Reachable))
            {
                var seen = new HashSet<string>();
                for (var a = n; a != null; a = T.Get(a.Parent))
                {
                    Assert.True(seen.Add(a.Id), $"parent cycle through {a.Id}");
                    Assert.True(a.Reachable, $"{a.Id} is the parent of a reachable node but unreachable");
                }
            }
        }

        [Fact]
        public void BestOptionIsTheShallowest()
        {
            foreach (var n in T.Nodes.Values.Where(n => n.Reachable && n.Options.Count > 0 && n.Kind != "level"))
            {
                Assert.NotNull(n.Best);
                foreach (var o in n.Options.Where(o => o.Req.All(r => T.Get(r)?.Reachable == true)))
                {
                    var d = T.Via(n, o);
                    Assert.True(d >= n.Depth, $"{n.Id}: an option reaches depth {d} < {n.Depth}");
                }
            }
        }

        [Fact]
        public void BossesWeighMoreThanCraftingChains()
        {
            // the Ashlands bowl needs Mélange brûlant (long crafting chain) and spices sold after Fader: Fader wins
            Assert.Equal("SpiceAshlands", T.Get("FeastAshlands_Material").Parent);
            Assert.Equal(7, T.Get("mob:Fader").Depth.Bosses);   // Eikthyr, the Elder, Bonemass, Moder, Yagluth, the Queen, Fader itself
        }

        [Fact]
        public void DvergrTrophyComesFromTheMistlands()
        {
            // regression: it used to light up the Deep North (the imprisoned dvergr drops it too)
            var trophy = T.Get("TrophyDvergr");
            Assert.True(trophy.Reachable);
            Assert.Equal(Tree.Eras.ToList().IndexOf("Mistlands"), trophy.Era);
            Assert.DoesNotContain("mob:DvergerDeepNorth", trophy.Best.Req);
        }

        [Fact]
        public void BloodgoldChainIsReachable()
        {
            // regression: the ore is only in Deep North locations, behind a tier 6 pickaxe; the whole chain was missing
            foreach (var id in new[] { "GoldOre", "Gold", "SwordGold", "ArmorDeepNorthHeavyChest" })
                Assert.True(T.Get(id)?.Reachable == true, id + " unreachable");
        }

        [Fact]
        public void YggdrasilShootsNeedAnyTierFourToolNotOnlyBombs()
        {
            // regression: tier 4 with no single damage type used to mean "pickaxe", and only bombs reach that
            var y = T.Get("YggdrasilWood");
            Assert.Contains(y.Options, o => o.Req.Contains("tool:chop@4"));
            Assert.DoesNotContain("tool:pickaxe@4", y.Best.Req);
        }

        [Fact]
        public void BossesAreSummonedAtTheirAltarAndBiomesFollowTheBosses()
        {
            Assert.Contains(T.Get("mob:Eikthyr").Options, o => o.Req.Contains("TrophyDeer"));
            Assert.Contains(T.Get("biome:BlackForest").Options, o => o.Req.SequenceEqual(new[] { "mob:Eikthyr" }));
            Assert.Contains(T.Get("mob:FrozenKing").Options, o => o.Req.Contains("gate:LastBossGate_Open"));
        }

        [Fact]
        public void ImportanceRanksAndTiers()
        {
            var r = T.Nodes.Values.Where(n => n.Reachable).ToList();
            Assert.Equal(r.Count, T.ImpTotal);
            Assert.Equal(Enumerable.Range(1, r.Count), r.Select(n => n.ImpRank).OrderBy(x => x));
            Assert.All(r, n => Assert.InRange(n.ImpTier, 0, 5));
            // nothing needs it -> tier 0; something needs it -> tier 1..5, and every tier is used
            Assert.All(r, n => Assert.Equal(T.Unlocks.ContainsKey(n.Id), n.ImpTier > 0));
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, r.Select(n => n.ImpTier).Distinct().OrderBy(x => x));
            Assert.True(T.Get("Wood").ImpTier >= 4, "wood should be among the most useful");
        }
    }

    /// The solver on small hand-made trees.
    public class SolveTests
    {
        static Tree Make(params (string id, string[][] opts)[] nodes)
        {
            var t = new Tree();
            foreach (var (id, opts) in nodes)
            {
                var n = t.Make(id, id.StartsWith("biome:") ? "biome" : "item", null);
                foreach (var o in opts) n.Add(o, new JObject { ["t"] = "test" });
            }
            t.Solve();
            return t;
        }
        static string[][] Opts(params string[][] o) => o;
        static string[] R(params string[] r) => r;

        [Fact]
        public void DepthIsTheHardestRequirementOfTheEasiestWay()
        {
            var t = Make(("biome:Meadows", Opts(R())), ("a", Opts(R("biome:Meadows"))), ("b", Opts(R("a"))),
                         ("c", Opts(R("a", "b"), R("biome:Meadows"))));
            Assert.Equal(new Depth(0, 0), t.Get("biome:Meadows").Depth);
            Assert.Equal(new Depth(0, 1), t.Get("a").Depth);
            Assert.Equal(new Depth(0, 2), t.Get("b").Depth);
            Assert.Equal(new Depth(0, 1), t.Get("c").Depth);                       // the second way is shorter
            Assert.Equal(new[] { "biome:Meadows" }, t.Get("c").Best.Req);
        }

        [Fact]
        public void MissingRequirementMeansUnreachable()
        {
            var t = Make(("biome:Meadows", Opts(R())), ("x", Opts(R("nowhere"))), ("y", Opts(R("x"))));
            Assert.False(t.Get("x").Reachable);
            Assert.False(t.Get("y").Reachable);
        }

        [Fact]
        public void UnlocksListWhatEachNodeLeadsTo()
        {
            var t = Make(("biome:Meadows", Opts(R())), ("a", Opts(R("biome:Meadows"))), ("b", Opts(R("a"))), ("c", Opts(R("a"))));
            Assert.Equal(new[] { "b", "c" }, t.Unlocks["a"].OrderBy(x => x));
        }

        [Fact]
        public void SameRequirementsMergeIntoOneOption()
        {
            var t = new Tree(); var n = t.Make("x", "item", null);
            n.Add(new[] { "a", "b" }, new JObject { ["t"] = "craft" });
            n.Add(new[] { "b", "a" }, new JObject { ["t"] = "buy" });
            Assert.Single(n.Options);
            Assert.Equal(2, n.Options[0].How.Count);
        }
    }

    public class EvidenceTests
    {
        [Fact]
        public void EveryKindOfFactFollowsTheSameRule()
        {
            // a kill name and a trophy shared with a Deep North variant, plus a fact only the deep one has
            var facts = new Dictionary<string, List<string>> {
                ["mob:Greydwarf"] = new List<string> { "kill:$enemy_greydwarf", "drop:TrophyGreydwarf" },
                ["mob:Greydwarf_Frozen"] = new List<string> { "kill:$enemy_greydwarf", "drop:TrophyGreydwarf", "kill:Greydwarf_Frozen" } };
            var depth = new Dictionary<string, int> { ["mob:Greydwarf"] = 1, ["mob:Greydwarf_Frozen"] = 718 };
            var has = new HashSet<string> { "kill:$enemy_greydwarf", "drop:TrophyGreydwarf" };
            Assert.Equal(new[] { "mob:Greydwarf" }, Evidence.Proven(facts, depth, has.Contains).ToArray());
            has.Add("kill:Greydwarf_Frozen");                                  // its own fact still proves it
            Assert.Equal(2, Evidence.Proven(facts, depth, has.Contains).Count);
        }

        [Fact]
        public void SharedKillNameOnlyProvesTheEasiestCreature()
        {
            // kill stats are by name: a Meadows greydwarf kill must not count for the Deep North's frozen greydwarf
            var t = GameTreeTests.Load();
            var names = new Dictionary<string, List<string>> {
                ["Greydwarf"] = new List<string> { "$enemy_greydwarf" }, ["Greydwarf_Frozen"] = new List<string> { "$enemy_greydwarf" } };
            var depth = new Dictionary<string, Depth> { ["Greydwarf"] = t.Get("mob:Greydwarf").Depth, ["Greydwarf_Frozen"] = t.Get("mob:Greydwarf_Frozen").Depth };
            var easiest = Evidence.Easiest(names, depth);
            Assert.True(Evidence.Proves("$enemy_greydwarf", depth["Greydwarf"], easiest));
            Assert.False(Evidence.Proves("$enemy_greydwarf", depth["Greydwarf_Frozen"], easiest));
        }

        [Fact]
        public void SharedTrophyOnlyProvesTheEasiestCreatures()
        {
            var drops = new Dictionary<string, List<string>> {
                ["Dverger"] = new List<string> { "TrophyDvergr", "Coins" },
                ["DvergerMage"] = new List<string> { "TrophyDvergr" },
                ["DvergerDeepNorth"] = new List<string> { "TrophyDvergr" },
                ["NotInTree"] = new List<string> { "TrophyDvergr" } };
            var depth = new Dictionary<string, int> { ["Dverger"] = 17, ["DvergerMage"] = 17, ["DvergerDeepNorth"] = 27 };
            var e = Evidence.Easiest(drops, depth);
            Assert.Equal(17, e["TrophyDvergr"]);
            Assert.True(Evidence.Proves("TrophyDvergr", 17, e));
            Assert.False(Evidence.Proves("TrophyDvergr", 27, e));
        }

        [Fact]
        public void UnknownDropProves()
        {
            Assert.True(Evidence.Proves("TrophyBoar", 3, new Dictionary<string, int>()));
        }
    }

    public class RulesTests
    {
        static Dictionary<string, int> M(int blunt, int slash, int pierce, int chop, int pickaxe) => new Dictionary<string, int> {
            ["blunt"] = blunt, ["slash"] = slash, ["pierce"] = pierce, ["chop"] = chop, ["pickaxe"] = pickaxe };

        static void Is(string[] kinds, string verb, (List<string> kinds, string verb) got)
        {
            Assert.Equal(kinds, got.kinds); Assert.Equal(verb, got.verb);
        }

        [Fact] public void TreesNeedAnAxe() => Is(new[] { "chop" }, "chop", Rules.Breaking(2, true, null));
        [Fact] public void OreNeedsAPickaxe() => Is(new[] { "pickaxe" }, "mine", Rules.Breaking(6, false, M(3, 3, 3, 3, 0)));
        [Fact] public void ChopOnlyNeedsAnAxe() => Is(new[] { "chop" }, "chop", Rules.Breaking(0, false, M(3, 3, 3, 0, 3)));
        [Fact] public void TieredWithoutSingleTypeTakesAnyTool() =>
            Is(new[] { "chop", "pickaxe" }, "break", Rules.Breaking(4, false, M(0, 0, 0, 0, 0)));
        [Fact] public void TieredImmuneToChopTakesAPickaxe() =>
            Is(new[] { "pickaxe" }, "break", Rules.Breaking(4, false, M(0, 0, 0, 3, 0)));
        [Fact] public void UntieredAnythingBreaksIt() => Is(new[] { "" }, "break", Rules.Breaking(0, false, M(0, 0, 0, 0, 0)));
        [Fact] public void IgnoreCountsAsImmune() { Assert.True(Rules.Immune(3)); Assert.True(Rules.Immune(4)); Assert.False(Rules.Immune(0)); }
    }

    public class GridTests
    {
        [Theory]
        [InlineData(1, 1, 1)] [InlineData(5, 1, 5)] [InlineData(6, 2, 3)] [InlineData(7, 2, 4)]
        [InlineData(11, 3, 4)] [InlineData(15, 3, 5)] [InlineData(16, 3, 6)]
        public void LeafBoxes(int n, int rows, int cols) => Assert.Equal((rows, cols), Grid.Leaves(n));

        [Fact]
        public void LeafBoxesHoldEveryTileAndStayFiveWideUpToFifteen()
        {
            for (int n = 1; n <= 60; n++)
            {
                var (r, c) = Grid.Leaves(n);
                Assert.True(r * c >= n && r <= Grid.MaxRows);
                if (n <= 15) Assert.True(c <= Grid.MaxCols);
            }
        }

        [Fact]
        public void GroupPanelsAreAtMostFiveWide()
        {
            for (int n = 1; n <= 60; n++)
            {
                var (r, c) = Grid.Popup(n);
                Assert.True(c <= 5 && r * c >= n && (r - 1) * c < n);
            }
        }
    }
}
