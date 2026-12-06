using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace UnlockTree
{
    /// Theme pages, like Minecraft's advancement tabs. A node can belong to several themes
    /// (a sword is both crafting and combat). Biomes belong to every theme: they are the spine of each tree.
    public static class Themes
    {
        public const string Everything = "all";   // the page with every step; every node belongs to it
        public static readonly (string key, string en, string fr)[] All = {
            (Everything, "All", "Tout"), ("explore", "Exploration", "Exploration"), ("craft", "Crafting", "Artisanat"), ("build", "Building", "Construction"),
            ("combat", "Combat", "Combat"), ("food", "Food & farming", "Cuisine & culture") };

        static readonly HashSet<int> Weapons = new HashSet<int> { 3, 4, 14, 20, 22, 5 };       // one/two-handed, bow, torch?, shield
        static readonly HashSet<int> Armour = new HashSet<int> { 6, 7, 11, 17, 18 };
        static readonly HashSet<int> Ammo = new HashSet<int> { 9, 23 };
        static readonly HashSet<string> Gather = new HashSet<string> { "pick", "mine", "chop", "break", "loot", "fish", "drop", "spawn", "roam", "buy" };
        static readonly HashSet<string> FoodStations = new HashSet<string> { "piece_cauldron", "piece_cookingstation", "piece_cookingstation_iron",
            "piece_oven", "fermenter", "piece_preptable", "piece_MeadCauldron" };

        static bool Vehicle(string id)
        {
            var g = ZNetScene.instance ? ZNetScene.instance.GetPrefab(id) : null;
            return g && (g.GetComponent<Ship>() || g.GetComponent<Vagon>() || g.GetComponent<TeleportWorld>());
        }

        public static HashSet<string> Of(Tree t, Node n)
        {
            var s = new HashSet<string> { Everything };
            var hows = n.Options.SelectMany(o => o.How).Select(h => (string)h["t"]).ToList();
            var bestHow = n.Best?.How.Select(h => (string)h["t"]).FirstOrDefault();
            switch (n.Kind)
            {
                case "biome": foreach (var th in All) s.Add(th.key); break;
                case "gate": s.Add("explore"); s.Add("combat"); break;
                case "mob": case "boss": s.Add("combat"); if (n.Kind == "boss") s.Add("explore"); break;
                case "piece": case "station": case "level": s.Add("build");
                    if (n.Kind != "piece") s.Add("craft");
                    if (FoodStations.Contains(n.Station ?? n.Id)) s.Add("food");
                    // feasts are set down with the serving tray: building pieces, but food too
                    if (n.Options.Any(o => o.How.Any(h => (string)h["tool"] == "Feaster"))) s.Add("food");
                    if (Vehicle(n.Id)) s.Add("explore");
                    break;
                case "tool": s.Add("craft"); s.Add("explore"); break;
                case "item":
                    var it = n.ItemType;
                    bool crafted = hows.Contains("craft") || hows.Contains("convert");
                    if (Weapons.Contains(it) || Armour.Contains(it) || Ammo.Contains(it)) { s.Add("combat"); if (crafted) s.Add("craft"); }
                    else if (it == 2) s.Add("food");                                   // consumables: food, meads, potions
                    else if (it == 13) s.Add("combat");                                // trophies
                    else if (it == 19 || it == 15) { s.Add("craft"); s.Add("explore"); }  // tools, utility
                    else
                    {
                        if (bestHow != null && Gather.Contains(bestHow) || !crafted) s.Add("explore");
                        if (crafted) s.Add("craft");
                    }
                    if (hows.Contains("grow") || n.Options.Any(o => o.Req.Any(r => FoodStations.Contains(r)))) s.Add("food");
                    break;
                default: s.Add("explore"); break;
            }
            return s;
        }
    }
}
