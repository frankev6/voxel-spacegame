using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data.Definitions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.Editor.Content
{
    /// <summary>DEV-034: the districts in content cover every kind and host the request named, and the empty ones are spread out beyond
    /// the Hollow system (whose bodies reach about 500 km from the playground's origin), so stand-ins never overlap.</summary>
    public sealed class DistrictContentTests
    {
        static List<DistrictDefinition> All() => AssetDatabase.FindAssets("t:" + nameof(DistrictDefinition), new[] { "Assets/Game/Content" })
            .Select(g => AssetDatabase.LoadAssetAtPath<DistrictDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(d => d != null).ToList();

        [Test]
        public void Districts_CoverRequestedKindsAndHosts()
        {
            var all = All();
            Assert.GreaterOrEqual(all.Count, 15);
            foreach (var kind in new[] { DistrictKind.Planet, DistrictKind.MiningSite, DistrictKind.FactoryBase, DistrictKind.ArmyBase, DistrictKind.CivilianBase,
                DistrictKind.ReconBase, DistrictKind.ShipManufacturingFacility, DistrictKind.Vault, DistrictKind.ShipAndWeaponsFactory })
                Assert.IsTrue(all.Any(d => d.Kind == kind), "no " + kind);
            foreach (DistrictHost host in Enum.GetValues(typeof(DistrictHost))) Assert.IsTrue(all.Any(d => d.Host == host), "no " + host);
            Assert.IsTrue(all.Any(d => d.PlaygroundGoto == "playground goto=hollow"), "the Hollow is on the map");
        }

        [Test]
        public void EmptyDistricts_ClearOfTheSystemAndEachOther()
        {
            var empty = All().Where(d => d.IsEmpty).ToList();
            foreach (var d in empty)
            {
                Assert.Greater(d.WorldKm.magnitude, 450, d.IdString + " is inside the Hollow system");
                foreach (var other in empty)
                    if (!ReferenceEquals(d, other)) Assert.Greater(Vector2.Distance(d.WorldKm, other.WorldKm), 200, d.IdString + " is close to " + other.IdString);
            }
        }
    }
}
