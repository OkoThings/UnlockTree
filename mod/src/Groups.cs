using System.Collections.Generic;
using System.Linq;
using System;

namespace UnlockTree
{
    /// Steps of the same sort that hang off the same parent (the walls you can build once you have wood, the
    /// armour pieces a forge level unlocks) are drawn as one tile. Clicking the tile opens a panel with its members
    /// floating over the page (Window.Tree.cs, Popup).
    public static partial class Groups
    {
        public const int Min = 3;

        // ItemDrop.ItemData.ItemType -> bucket; several types share one (every kind of weapon, every armour slot)
        static readonly Dictionary<int, string> Bucket = new Dictionary<int, string> {
            [1] = "material", [2] = "consumable", [3] = "weapon", [4] = "weapon", [14] = "weapon", [20] = "weapon", [22] = "weapon",
            [5] = "shield", [6] = "armour", [7] = "armour", [11] = "armour", [12] = "armour", [17] = "armour",
            [9] = "ammo", [23] = "ammo", [13] = "trophy", [15] = "tool", [19] = "tool", [18] = "trinket", [24] = "trinket",
            [16] = "misc", [21] = "fish", [10] = "misc" };
        static readonly Dictionary<string, (string en, string fr)> BucketName = new Dictionary<string, (string, string)> {
            ["material"] = ("Materials", "Matériaux"), ["consumable"] = ("Food & potions", "Nourriture et potions"),
            ["weapon"] = ("Weapons", "Armes"), ["shield"] = ("Shields", "Boucliers"), ["armour"] = ("Armour", "Armures"),
            ["ammo"] = ("Ammunition", "Munitions"), ["trophy"] = ("Trophies", "Trophées"), ["tool"] = ("Tools", "Outils"),
            ["trinket"] = ("Trinkets", "Bibelots"), ["misc"] = ("Miscellaneous", "Divers"), ["fish"] = ("Fish", "Poissons"),
            ["mob"] = ("Creatures", "Créatures"), ["piece"] = ("Building", "Construction") };

        /// The sort of a step, for grouping; null = never grouped (biomes, bosses, stations, tools tiers...).
        /// "piece:<category>:<main material>", from the game's prefabs (Groups.Names.cs); null when unknown.
        public static Func<string, string> PieceSort = id => null;
        public static string Key(Node n) => KeyCache.TryGetValue(n.Id, out var k) ? k : KeyCache[n.Id] = ComputeKey(n);
        static readonly Dictionary<string, string> KeyCache = new Dictionary<string, string>();   // prefabs don't change in a session
        static string ComputeKey(Node n)
        {
            switch (n.Kind)
            {
                case "piece": return PieceSort(n.Id) ?? "piece";   // build-menu category, then main material
                case "item": return Bucket.TryGetValue(n.ItemType, out var b) ? "item:" + b : "item:misc";
                case "mob": return "mob";
            }
            return null;
        }

    }
}
