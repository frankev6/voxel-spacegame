using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Data.Definitions;
using Game.Data.Services;
using Game.Data.Validation;
using Game.Presentation.Presenters;
using Game.UI.Data;
using Game.UI.ViewModels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Presentation
{
    /// <summary>DEV-034: the district map's nodes, details, confirmation and teleport, without a panel.</summary>
    public sealed class DistrictMapPresenterTests
    {
        readonly List<UnityEngine.Object> made = new();
        [TearDown] public void Cleanup() { foreach (var o in made) UnityEngine.Object.DestroyImmediate(o); made.Clear(); }

        sealed class Travel : IDistrictTravel
        {
            internal DistrictDefinition At; internal DistrictDefinition Moved;
            public DistrictDefinition Current => At;
            public bool CanTeleport(DistrictDefinition district, out string reason)
            { reason = ReferenceEquals(district, At) ? "You are already here." : ""; return !ReferenceEquals(district, At); }
            public bool Teleport(DistrictDefinition district, out string message) { Moved = district; At = district; message = "Teleported to " + district.DisplayName + "."; return true; }
        }

        static void Set(object owner, string name, object value)
        {
            for (var type = owner.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(owner, value); return; }
            }
            throw new ArgumentException(name);
        }
        T Make<T>(string id) where T : ContentDefinition
        { var d = ScriptableObject.CreateInstance<T>(); made.Add(d); Set(d, "id", id); return d; }
        DistrictDefinition District(string id, string region, FactionDefinition owner, Vector2 map, string go = "")
        {
            var d = Make<DistrictDefinition>(id);
            Set(d, "displayName", id.Substring(9)); Set(d, "region", region); Set(d, "owner", owner); Set(d, "blurb", "About " + id);
            Set(d, "kind", DistrictKind.MiningSite); Set(d, "host", DistrictHost.LargeAsteroidSurface); Set(d, "lifeform", DistrictLifeform.Human);
            Set(d, "mapPosition", map); Set(d, "playgroundGoto", go);
            return d;
        }

        sealed class Fixture
        {
            internal DistrictMapPresenter Presenter; internal DistrictMapViewModel Model; internal List<DistrictDefinition> Districts;
            internal readonly List<(ConfirmRequest Request, Action<int> Chosen)> Asks = new(); internal readonly List<string> Notes = new();
        }
        Fixture Build()
        {
            var clan = Make<FactionDefinition>("faction_test_clan"); Set(clan, "displayName", "Test Clan"); Set(clan, "mapColorToken", "--color-faction-khuchad-clan");
            var f = new Fixture { Model = new DistrictMapViewModel() };
            f.Districts = new List<DistrictDefinition>
            {
                District("district_a_hub", "Home", clan, new Vector2(0, 0), "playground goto=hollow"),
                District("district_b_quarry", "West", clan, new Vector2(-200, 0)),
                District("district_c_forge", "West", null, new Vector2(-260, 60)),
            };
            var catalog = ContentCatalog.Build(new List<ContentDefinition>(f.Districts), new ValidationReport("test"));
            f.Presenter = new DistrictMapPresenter(f.Model, catalog, (request, chosen) => f.Asks.Add((request, chosen)), f.Notes.Add);
            return f;
        }

        [Test]
        public void Map_NodesLinesAndDetails()
        {
            var f = Build(); var model = f.Model; var data = model.Data;
            Assert.AreEqual(3, data.Points.Count);
            Assert.AreEqual("--color-faction-khuchad-clan", data.Points[0].ColorToken, "the owner's colour");
            Assert.AreEqual("--color-faction-neutral", data.Points[2].ColorToken, "nobody holds it");
            // West is one line (its tree) and one gated line to the hub's region
            Assert.AreEqual(2, data.Lines.Count);
            Assert.IsTrue(data.Lines.Exists(l => l.Gated && (l.A == 0 || l.B == 0)));
            f.Presenter.Select(1);
            Assert.AreEqual("b_quarry", model.SelectedName); Assert.AreEqual("West", model.SelectedRegion);
            StringAssert.Contains("Type: Mining site", model.SelectedFacts); StringAssert.Contains("Built on: Large asteroid (surface)", model.SelectedFacts);
            StringAssert.Contains("Held by: Test Clan", model.SelectedFacts); StringAssert.Contains("Lifeform: Human", model.SelectedFacts);
            Assert.AreEqual("About district_b_quarry", model.SelectedBlurb);
            Assert.IsTrue((data.Points[1].Flags & MapPointFlags.Selected) != 0);
            Assert.IsFalse(model.CanTeleport, "nothing bound outside the playground");
            Assert.AreEqual(DistrictMapPresenter.NoTravel, model.TeleportBlockedReason);
            f.Presenter.Select(2); StringAssert.Contains("Held by: Nobody", model.SelectedFacts);
            f.Presenter.Dispose();
        }

        [Test]
        public void Teleport_AsksThenMoves()
        {
            var f = Build(); var model = f.Model;
            var travel = new Travel { At = f.Districts[0] }; f.Presenter.BindTravel(travel);
            Assert.IsTrue((model.Data.Points[0].Flags & MapPointFlags.Current) != 0); Assert.AreEqual(1, model.Data.Markers.Count);
            f.Presenter.Select(0); Assert.IsFalse(model.CanTeleport); Assert.AreEqual("You are already here.", model.TeleportBlockedReason);
            f.Presenter.Select(1); Assert.IsTrue(model.CanTeleport);
            f.Presenter.Teleport();
            Assert.AreEqual(1, f.Asks.Count); StringAssert.Contains("b_quarry", f.Asks[0].Request.Title);
            f.Asks[0].Chosen(1); Assert.IsNull(travel.Moved, "Cancel does not move");
            f.Presenter.Teleport(); f.Asks[1].Chosen(0);
            Assert.AreSame(f.Districts[1], travel.Moved);
            CollectionAssert.AreEqual(new[] { "Teleported to b_quarry." }, f.Notes);
            Assert.IsTrue((model.Data.Points[1].Flags & MapPointFlags.Current) != 0, "the map follows the ship");
            Assert.IsFalse(model.CanTeleport, "now here");
            f.Presenter.UnbindTravel(travel); Assert.AreEqual(DistrictMapPresenter.NoTravel, model.TeleportBlockedReason);
            f.Presenter.Dispose();
        }
    }
}
