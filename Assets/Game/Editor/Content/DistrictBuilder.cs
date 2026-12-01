using System;
using System.IO;
using Game.Core;
using Game.Data.Definitions;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Content
{
    /// <summary>DEV-034: writes the district map's districts (Assets/Game/Content/Districts/district_*.asset) from the table below. Re-running
    /// rewrites every listed district in place; this table is the source, so edit it here rather than in the Inspector.
    /// The three existing playground places reach their own goto; every other district is empty for now (a plain stand-in for its
    /// host). A district's world position is its map position scaled by <see cref="KmPerMapUnit"/>, measured from the playground's
    /// origin (the Hollow), so the map's directions are true. The Hollow system's bodies reach about 400 km out; districts start at 450.</summary>
    public static class DistrictBuilder
    {
        const string Folder = "Assets/Game/Content/Districts/", Factions = "Assets/Game/Content/Factions/";
        public const float KmPerMapUnit = 2.2f;

        readonly struct Row
        {
            internal readonly string Id, Name, Region, Owner, Blurb, Goto; internal readonly DistrictLifeform Lifeform;
            internal readonly DistrictKind Kind; internal readonly DistrictHost Host; internal readonly Vector2 Map, WorldKm;
            internal Row(string id, string name, string region, string owner, DistrictLifeform lifeform, DistrictKind kind, DistrictHost host,
                Vector2 map, string blurb, string go = null, Vector2? worldKm = null)
            {
                Id = id; Name = name; Region = region; Owner = owner; Lifeform = lifeform; Kind = kind; Host = host; Map = map; Blurb = blurb;
                Goto = go ?? ""; WorldKm = worldKm ?? map * KmPerMapUnit;
            }
        }

        const string Hollow = "The Hollow system", Scatter = "The Scatter Reach", Alliance = "The Alliance Exchange", Border = "The Vestari Border", Dark = "The Dark";

        [Game.Core.StaticStateOk("constant content table")]
        static readonly Row[] Rows =
        {
            // the existing playground places, at the centre of the map (their world positions are HollowLayout.Offset and the extraction offsets)
            new("district_the_hollow", "The Hollow", Hollow, "faction_khuchad_clan", DistrictLifeform.Human, DistrictKind.Capital, DistrictHost.GiantAsteroidInterior,
                new Vector2(0, 0), "The Khuchad Clan's haven, hollowed out of a giant asteroid over VESHA. Traders, the Quartermaster's refit bay and the race portal. The Clan keeps the peace here.",
                "playground goto=hollow", new Vector2(9, 0)),
            new("district_tollhouse_nine", "Tollhouse Nine", Hollow, "faction_tlaxcala", DistrictLifeform.Human, DistrictKind.TradingPost, DistrictHost.DeepSpaceStation,
                new Vector2(44, -34), "\"The Lantern\": a bustling toll town on five levels round the Well, with its station core in the Cradle on six tethers. The board at the Rock has a job here.",
                "extraction goto=lantern", new Vector2(9, -7)),
            new("district_the_rock", "The Rock", Hollow, null, DistrictLifeform.Human, DistrictKind.Hideout, DistrictHost.LargeAsteroidSurface,
                new Vector2(-34, 28), "The crew's den: a cave in a drifting rock, with the Table, the board and the empty socket. Dig and build here.",
                "extraction goto=den", new Vector2(-6.5f, 5.5f)),

            // the Scatter Reach, west: Khuchad Clan industry
            new("district_ember_quarry", "Ember Quarry", Scatter, "faction_khuchad_clan", DistrictLifeform.Human, DistrictKind.MiningSite, DistrictHost.LargeAsteroidSurface,
                new Vector2(-250, 70), "Clan cutters strip a large asteroid down to its iron heart. The pit crews work in shifts and sell the ore on at the Hollow."),
            new("district_slagforge", "Slagforge", Scatter, "faction_khuchad_clan", DistrictLifeform.Human, DistrictKind.FactoryBase, DistrictHost.GiantAsteroidInterior,
                new Vector2(-330, -20), "A factory dug into a giant asteroid, its furnaces fed straight from the quarries. Smoke vents from cracks all over the rock."),
            new("district_the_warhost", "The Warhost", Scatter, "faction_khuchad_clan", DistrictLifeform.Human, DistrictKind.ArmyBase, DistrictHost.LargeSpaceship,
                new Vector2(-260, -130), "The Clan's army lives aboard a single huge carrier. Its smaller ships come and go in swarms; outsiders are not welcome."),

            // the Alliance Exchange, north: the Triple Alliance (Tlaxcala)
            new("district_jade_terrace", "Jade Terrace", Alliance, "faction_tlaxcala", DistrictLifeform.Human, DistrictKind.CivilianBase, DistrictHost.OrbitalPlatform,
                new Vector2(-70, 270), "Terraced habitats on a platform held above a green world. The Alliance's houses keep their families and their brokers here."),
            new("district_house_foundry", "House Foundry Three", Alliance, "faction_tlaxcala", DistrictLifeform.Human, DistrictKind.ShipManufacturingFacility, DistrictHost.DeepSpaceStation,
                new Vector2(60, 300), "A free-floating station that builds hulls to order for whichever house pays first. Slipways line its spine."),
            new("district_triple_arsenal", "The Triple Arsenal", Alliance, "faction_tlaxcala", DistrictLifeform.Human, DistrictKind.ShipAndWeaponsFactory, DistrictHost.GasGiantCloudRig,
                new Vector2(175, 230), "Rigs hanging in a gas giant's cloud deck turn out ships and the guns to arm them. Each house runs its own line."),
            new("district_counting_house", "The Counting House", Alliance, "faction_tlaxcala", DistrictLifeform.Human, DistrictKind.Vault, DistrictHost.GiantAsteroidInterior,
                new Vector2(-180, 220), "The Alliance's vault, sealed deep inside a giant asteroid. What the three houses owe one another is kept here."),

            // the Vestari Border, east
            new("district_pearl_watch", "Pearl Watch", Border, "faction_vestari", DistrictLifeform.Vestari, DistrictKind.ReconBase, DistrictHost.MoonSurface,
                new Vector2(280, 60), "A listening post on a pale moon at the edge of Vestari space. Nothing crosses the border without Pearl Watch seeing it."),
            new("district_isel", "Isel", Border, "faction_vestari", DistrictLifeform.Vestari, DistrictKind.Planet, DistrictHost.Planet,
                new Vector2(380, -40), "A Vestari world under ice-blue skies. Foreign ships are turned back at the edge of its orbit."),
            new("district_glass_choir", "The Glass Choir", Border, "faction_vestari", DistrictLifeform.Vestari, DistrictKind.ResearchStation, DistrictHost.DeepSpaceStation,
                new Vector2(300, -150), "A research station of pearl and obsidian where the Vestari study what they call the Aksharan record."),

            // the Dark, south: the raiders, the Xeno, and what nobody holds
            new("district_gallows_hulk", "The Gallows Hulk", Dark, "faction_raiders", DistrictLifeform.Human, DistrictKind.Prison, DistrictHost.LargeSpaceship,
                new Vector2(-120, -250), "A raider prison ship that never stops moving. Its captives are sold back to whoever can pay."),
            new("district_brood_wreck", "The Brood Wreck", Dark, "faction_xeno", DistrictLifeform.Xeno, DistrictKind.Hive, DistrictHost.Wreck,
                new Vector2(30, -300), "Something grown has filled the hulk of a dead warship. Its veins glow through the holes in the hull."),
            new("district_quiet_vault", "The Quiet Vault", Dark, null, DistrictLifeform.Unknown, DistrictKind.Vault, DistrictHost.DeepSpaceStation,
                new Vector2(170, -260), "A sealed station that answers no hail. Nobody claims it, and the ships sent to open it did not come back."),
            new("district_ark_refinery", "ARK Refinery", Dark, "faction_ark", DistrictLifeform.Human, DistrictKind.Refinery, DistrictHost.MoonSurface,
                new Vector2(-260, -250), "The ARK expedition's refinery on a dead moon: fuel for a fleet a long way from home."),
        };

        [MenuItem("Game/Content/Build Districts")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            foreach (var row in Rows)
            {
                string path = Folder + row.Id + ".asset";
                var def = AssetDatabase.LoadAssetAtPath<DistrictDefinition>(path);
                if (def == null) { def = ScriptableObject.CreateInstance<DistrictDefinition>(); AssetDatabase.CreateAsset(def, path); }
                FactionDefinition owner = null;
                if (!string.IsNullOrEmpty(row.Owner))
                {
                    owner = AssetDatabase.LoadAssetAtPath<FactionDefinition>(Factions + row.Owner + ".asset");
                    if (owner == null) throw new InvalidOperationException("DistrictBuilder: missing faction " + row.Owner);
                }
                var so = new SerializedObject(def);
                so.FindProperty("id").stringValue = row.Id;
                so.FindProperty("displayName").stringValue = row.Name;
                so.FindProperty("region").stringValue = row.Region;
                so.FindProperty("owner").objectReferenceValue = owner;
                so.FindProperty("lifeform").enumValueIndex = (int)row.Lifeform;
                so.FindProperty("kind").enumValueIndex = (int)row.Kind;
                so.FindProperty("host").enumValueIndex = (int)row.Host;
                so.FindProperty("blurb").stringValue = row.Blurb;
                so.FindProperty("mapPosition").vector2Value = row.Map;
                so.FindProperty("worldKm").vector2Value = row.WorldKm;
                so.FindProperty("playgroundGoto").stringValue = row.Goto;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(def);
            }
            AssetDatabase.SaveAssets(); ContentDatabaseBuilder.Rebuild();
            GameLog.Info("Content", $"Built {Rows.Length} districts (DEV-034).");
        }

        /// <summary>Batch entry: Unity -batchmode -executeMethod Game.Editor.Content.DistrictBuilder.BuildAndQuit.</summary>
        public static void BuildAndQuit()
        {
            int code = 0;
            try { Build(); } catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
