using UnityEngine;

namespace Game.Data.Definitions
{
    /// <summary>DEV-034 (SPEC-70, ADR-0125): one place on the district map (M). Who holds it, what lifeform lives there, what kind of
    /// place it is and what it is built on, a blurb for the map, where its node sits on the map and where it is in the playground's
    /// world. DistrictBuilder writes the assets; the playground teleports to them. Data only.</summary>
    [ContentIdPrefix("district_")]
    [CreateAssetMenu(menuName = "Game/Content/World/District", fileName = "district_new")]
    public sealed class DistrictDefinition : ContentDefinition
    {
        [SerializeField] private string displayName;
        [SerializeField] private string region;                         // the map's grouping, e.g. "The Hollow system"
        [SerializeField] private FactionDefinition owner;               // null = nobody holds it
        [SerializeField] private DistrictLifeform lifeform;
        [SerializeField] private DistrictKind kind;
        [SerializeField] private DistrictHost host;
        [SerializeField, TextArea(2, 6)] private string blurb;
        [SerializeField] private Vector2 mapPosition;                   // the node on the district map (map units, +y up)
        [SerializeField] private Vector2 worldKm;                       // flight-plane km from the playground's origin (x east, y north)
        [SerializeField] private string playgroundGoto;                 // an existing playground place's dev command; empty = this district's own spot

        public string DisplayName => displayName;
        public string Region => region;
        public FactionDefinition Owner => owner;
        public DistrictLifeform Lifeform => lifeform;
        public DistrictKind Kind => kind;
        public DistrictHost Host => host;
        public string Blurb => blurb;
        public Vector2 MapPosition => mapPosition;
        public Vector2 WorldKm => worldKm;
        public string PlaygroundGoto => playgroundGoto;
        /// <summary>Nothing is built here yet: the playground shows a plain stand-in for the host.</summary>
        public bool IsEmpty => string.IsNullOrEmpty(playgroundGoto);

        public override void Validate(Game.Data.Validation.ValidationScope scope, Game.Data.Validation.ContentValidationContext context)
        {
            base.Validate(scope, context);
            if (string.IsNullOrWhiteSpace(displayName)) scope.Error("DIST-E001", nameof(displayName), "A district needs a name.");
            if (string.IsNullOrWhiteSpace(blurb)) scope.Error("DIST-E002", nameof(blurb), "A district needs a blurb for the map.");
            if (!float.IsFinite(mapPosition.x) || !float.IsFinite(mapPosition.y)) scope.Error("DIST-E003", nameof(mapPosition), "The map position must be finite.");
            if (!float.IsFinite(worldKm.x) || !float.IsFinite(worldKm.y)) scope.Error("DIST-E004", nameof(worldKm), "The world position must be finite.");
        }
    }

    /// <summary>What kind of place a district is.</summary>
    public enum DistrictKind : byte
    {
        Planet = 0, MiningSite = 1, FactoryBase = 2, ArmyBase = 3, CivilianBase = 4, ReconBase = 5, ShipManufacturingFacility = 6,
        Vault = 7, ShipAndWeaponsFactory = 8, Refinery = 9, ResearchStation = 10, TradingPost = 11, Prison = 12, Shipyard = 13,
        Capital = 14, Hideout = 15, Derelict = 16, Hive = 17,
    }

    /// <summary>What a district is built on or in. Any kind of base can sit on any host.</summary>
    public enum DistrictHost : byte
    {
        LargeAsteroidSurface = 0,    // on the surface of a large asteroid
        GiantAsteroidInterior = 1,   // dug into a giant asteroid
        LargeSpaceship = 2,          // on or in a large spaceship
        OrbitalPlatform = 3,         // a platform held above a planet
        Planet = 4,                  // the planet itself, seen from orbit (planets are regions you fly over; exploration-slice.md)
        DeepSpaceStation = 5,        // a free-floating station, nothing below it
        MoonSurface = 6,             // on a moon's surface
        GasGiantCloudRig = 7,        // a rig hanging in a gas giant's cloud deck
        Wreck = 8,                   // inside the hulk of a dead ship
    }

    /// <summary>What lives in a district. The lore names humans (ARK, the clans, the Triple Alliance, raiders), the Vestari and the Xeno.</summary>
    public enum DistrictLifeform : byte { Unknown = 0, None = 1, Human = 2, Vestari = 3, Xeno = 4 }

    /// <summary>Player-facing words for the district enums.</summary>
    public static class DistrictText
    {
        public static string Kind(DistrictKind kind) => kind switch
        {
            DistrictKind.Planet => "Planet",
            DistrictKind.MiningSite => "Mining site",
            DistrictKind.FactoryBase => "Factory base",
            DistrictKind.ArmyBase => "Army base",
            DistrictKind.CivilianBase => "Civilian base",
            DistrictKind.ReconBase => "Recon base",
            DistrictKind.ShipManufacturingFacility => "Ship manufacturing facility",
            DistrictKind.Vault => "Vault",
            DistrictKind.ShipAndWeaponsFactory => "Ship & weapons factory",
            DistrictKind.Refinery => "Refinery",
            DistrictKind.ResearchStation => "Research station",
            DistrictKind.TradingPost => "Trading post",
            DistrictKind.Prison => "Prison",
            DistrictKind.Shipyard => "Shipyard",
            DistrictKind.Capital => "Capital",
            DistrictKind.Hideout => "Hideout",
            DistrictKind.Derelict => "Derelict",
            DistrictKind.Hive => "Hive",
            _ => kind.ToString(),
        };
        public static string Host(DistrictHost host) => host switch
        {
            DistrictHost.LargeAsteroidSurface => "Large asteroid (surface)",
            DistrictHost.GiantAsteroidInterior => "Giant asteroid (interior)",
            DistrictHost.LargeSpaceship => "Large spaceship",
            DistrictHost.OrbitalPlatform => "Orbital platform (above a planet)",
            DistrictHost.Planet => "Planet (from orbit)",
            DistrictHost.DeepSpaceStation => "Deep-space station",
            DistrictHost.MoonSurface => "Moon (surface)",
            DistrictHost.GasGiantCloudRig => "Gas giant cloud rig",
            DistrictHost.Wreck => "Wreck (inside a dead hulk)",
            _ => host.ToString(),
        };
        public static string Lifeform(DistrictLifeform lifeform) => lifeform switch
        {
            DistrictLifeform.None => "None (abandoned)",
            DistrictLifeform.Human => "Human",
            DistrictLifeform.Vestari => "Vestari",
            DistrictLifeform.Xeno => "Xeno",
            _ => "Unknown",
        };
    }
}
